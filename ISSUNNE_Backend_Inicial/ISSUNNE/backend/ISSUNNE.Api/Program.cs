using System.Security.Claims;
using System.Text;
using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.Monitoreo;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Authentication.JwtBearer;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Diagnostics;
using Microsoft.IdentityModel.Tokens;
using Microsoft.OpenApi.Models;
using Azure.Monitor.OpenTelemetry.AspNetCore;
using Microsoft.Extensions.Diagnostics.HealthChecks;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ISSUNNE")
    ?? throw new InvalidOperationException("No se encontró ConnectionStrings:ISSUNNE en la configuración.");

builder.Services.AddHttpContextAccessor(); // la auditoría registra qué usuario hizo cada cambio
builder.Services.AddDbContext<IssunneDbContext>(options =>
    options.UseSqlServer(connectionString)
        // Con MultipleActiveResultSets, EF avisa en cada transacción que no puede deshacer solo una parte.
        // No hace falta: ante un error, el guardado con auditoría deshace la transacción completa.
        .ConfigureWarnings(w => w.Ignore(SqlServerEventId.SavepointsDisabledBecauseOfMARS)));

// ---- Identity: usuarios, contraseñas, roles y bloqueo por intentos fallidos ----
builder.Services.AddIdentityCore<Usuario>(options =>
    {
        options.User.RequireUniqueEmail = true;
        options.Password.RequiredLength = 10;
        options.Password.RequireDigit = true;
        options.Password.RequireLowercase = true;
        options.Password.RequireUppercase = true;
        options.Password.RequireNonAlphanumeric = true;
        options.Lockout.AllowedForNewUsers = true;
        options.Lockout.MaxFailedAccessAttempts = 5;
        options.Lockout.DefaultLockoutTimeSpan = TimeSpan.FromMinutes(10);
    })
    .AddRoles<IdentityRole<long>>()
    .AddEntityFrameworkStores<IssunneDbContext>()
    .AddSignInManager()
    .AddDefaultTokenProviders(); // para restablecer contraseñas

// ---- JWT ----
var jwt = builder.Configuration.GetSection(JwtOptions.Seccion).Get<JwtOptions>() ?? new JwtOptions();
if (Encoding.UTF8.GetByteCount(jwt.Key) < 32)
    throw new InvalidOperationException(
        "Falta Jwt:Key o tiene menos de 32 caracteres. Configurala con user-secrets (ver README del backend); " +
        "nunca la guardes en appsettings.json.");
builder.Services.Configure<JwtOptions>(builder.Configuration.GetSection(JwtOptions.Seccion));
builder.Services.AddScoped<TokenService>();
builder.Services.AddScoped<ISSUNNE.Api.Planillas.Importador>();
builder.Services.AddScoped<ISSUNNE.Api.Data.DepuradorAuditoria>();
builder.Services.AddScoped<ISSUNNE.Api.Data.AvisoAdministradores>();
builder.Services.AddScoped<ISSUNNE.Api.Data.Avisos>();
// Una vez por día: borra los registros vencidos de la auditoría y avisa si queda un solo administrador general.
builder.Services.AddHostedService<ISSUNNE.Api.Data.TareasDiarias>();

// ---- Monitoreo: errores con código, /api/health y Application Insights (ver README) ----
builder.Services.AddSingleton<EstadoTareas>();
builder.Services.AddExceptionHandler<ManejadorErrores>();
builder.Services.AddProblemDetails();
builder.Services.AddHealthChecks()
    .AddDbContextCheck<IssunneDbContext>(Salud.Base)
    .AddCheck<ChequeoTareasDiarias>(Salud.TareasDiarias);
// Si la base no contesta en 5 segundos, se da por caída.
builder.Services.PostConfigure<HealthCheckServiceOptions>(o =>
{
    foreach (var registro in o.Registrations)
        registro.Timeout = TimeSpan.FromSeconds(5);
});
// Solo si está configurada la conexión (en Azure App Service, al vincular Application Insights).
if (!string.IsNullOrWhiteSpace(builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]))
    builder.Services.AddOpenTelemetry().UseAzureMonitor(o =>
        o.ConnectionString = builder.Configuration["APPLICATIONINSIGHTS_CONNECTION_STRING"]);

builder.Services.AddAuthentication(JwtBearerDefaults.AuthenticationScheme)
    .AddJwtBearer(options =>
    {
        options.MapInboundClaims = false; // conserva "sub" y "role" tal como vienen en el token
        options.TokenValidationParameters = new TokenValidationParameters
        {
            ValidateIssuer = true,
            ValidIssuer = jwt.Issuer,
            ValidateAudience = true,
            ValidAudience = jwt.Audience,
            ValidateIssuerSigningKey = true,
            IssuerSigningKey = new SymmetricSecurityKey(Encoding.UTF8.GetBytes(jwt.Key)),
            ValidateLifetime = true,
            ClockSkew = TimeSpan.FromMinutes(1),
            NameClaimType = "sub",
            RoleClaimType = "role"
        };
        // En cada pedido: el usuario debe existir, estar activo y conservar el mismo sello de seguridad.
        options.Events = new JwtBearerEvents
        {
            OnTokenValidated = async context =>
            {
                var userManager = context.HttpContext.RequestServices.GetRequiredService<UserManager<Usuario>>();
                var usuario = await userManager.FindByIdAsync(context.Principal?.FindFirst("sub")?.Value ?? string.Empty);
                var sello = context.Principal?.FindFirst(TokenService.ClaimSelloSeguridad)?.Value;
                if (usuario is null || !usuario.Activo || usuario.SecurityStamp != sello)
                    context.Fail("La sesión ya no es válida. Iniciá sesión nuevamente.");
                else if (usuario.DebeCambiarPassword)
                    (context.Principal!.Identity as ClaimsIdentity)!.AddClaim(new Claim(PasswordPendiente.Claim, "1"));
            }
        };
    });
builder.Services.AddAuthorization();

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen(options =>
{
    // Botón "Authorize" en Swagger para pegar el token obtenido en /api/auth/login.
    var esquema = new OpenApiSecurityScheme
    {
        Name = "Authorization",
        Type = SecuritySchemeType.Http,
        Scheme = "bearer",
        BearerFormat = "JWT",
        In = ParameterLocation.Header,
        Description = "Pegá el token obtenido en POST /api/auth/login (sin la palabra Bearer).",
        Reference = new OpenApiReference { Type = ReferenceType.SecurityScheme, Id = "Bearer" }
    };
    options.AddSecurityDefinition("Bearer", esquema);
    options.AddSecurityRequirement(new OpenApiSecurityRequirement { [esquema] = [] });
});
builder.Services.AddCors(options => options.AddPolicy("AngularLocal", policy =>
    policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

// Primero el registro, para que vea la respuesta final; después el manejo de errores.
app.UseMiddleware<RegistroPedidos>();
app.UseExceptionHandler();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AngularLocal");
app.UseAuthentication();
app.UseAuthorization();
app.UsePasswordPendiente();
app.MapControllers();
app.MapHealthChecks("/api/health", Salud.Opciones);

try
{
    await IdentitySeed.EjecutarAsync(app.Services, app.Configuration, app.Logger);
}
catch (Exception ex)
{
    // Si la base no está disponible la API arranca igual, para que /api/health responda.
    app.Logger.LogError(Errores.ParaRegistrar(ex), "No se pudieron crear los roles o el administrador inicial. ¿Está creada la base y ejecutados los scripts de database/scripts, en orden?");
}

app.Run();
