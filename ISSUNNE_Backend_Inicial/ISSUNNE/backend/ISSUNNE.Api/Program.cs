using ISSUNNE.Api.Data;
using Microsoft.EntityFrameworkCore;

var builder = WebApplication.CreateBuilder(args);

var connectionString = builder.Configuration.GetConnectionString("ISSUNNE")
    ?? throw new InvalidOperationException("No se encontró ConnectionStrings:ISSUNNE en la configuración.");

builder.Services.AddDbContext<IssunneDbContext>(options =>
    options.UseSqlServer(connectionString));

builder.Services.AddControllers();
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddCors(options => options.AddPolicy("AngularLocal", policy =>
    policy.WithOrigins("http://localhost:4200").AllowAnyHeader().AllowAnyMethod()));

var app = builder.Build();

if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}

app.UseCors("AngularLocal");
app.MapControllers();
app.MapGet("/api/health", () => Results.Ok(new { estado = "OK", aplicacion = "ISSUNNE API" }));
app.Run();
