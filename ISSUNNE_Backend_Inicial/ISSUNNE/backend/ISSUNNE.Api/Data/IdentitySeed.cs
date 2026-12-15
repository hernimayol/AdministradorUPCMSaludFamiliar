using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Identity;

namespace ISSUNNE.Api.Data;

/// <summary>
/// Al iniciar la API: crea los roles que falten y, si no hay ningún administrador,
/// crea el primero con los datos de la sección "AdminInicial" (user-secrets o variables de entorno).
/// </summary>
public static class IdentitySeed
{
    public static async Task EjecutarAsync(IServiceProvider services, IConfiguration config, ILogger logger)
    {
        using var scope = services.CreateScope();
        var roleManager = scope.ServiceProvider.GetRequiredService<RoleManager<IdentityRole<long>>>();
        var userManager = scope.ServiceProvider.GetRequiredService<UserManager<Usuario>>();

        foreach (var rol in Roles.Todos)
            if (!await roleManager.RoleExistsAsync(rol))
                await roleManager.CreateAsync(new IdentityRole<long>(rol));

        if ((await userManager.GetUsersInRoleAsync(Roles.Administrador)).Count > 0)
            return;

        var email = config["AdminInicial:Email"];
        var password = config["AdminInicial:Password"];
        if (string.IsNullOrWhiteSpace(email) || string.IsNullOrWhiteSpace(password))
        {
            logger.LogWarning("No hay ningún usuario ADMINISTRADOR. Configurá AdminInicial:Email y AdminInicial:Password " +
                              "(ver README) y reiniciá la API para crearlo.");
            return;
        }

        var admin = new Usuario
        {
            Nombre = config["AdminInicial:Nombre"] ?? "Administrador",
            Email = email,
            UserName = email,
            Activo = true,
            DebeCambiarPassword = true, // la inicial queda escrita en la configuración
            FechaAlta = DateTime.UtcNow
        };
        var resultado = await userManager.CreateAsync(admin, password);
        if (resultado.Succeeded)
            resultado = await userManager.AddToRoleAsync(admin, Roles.Administrador);

        if (resultado.Succeeded)
            logger.LogInformation("Se creó el administrador inicial {Email}.", email);
        else
            logger.LogError("No se pudo crear el administrador inicial: {Errores}",
                string.Join(" ", resultado.Errors.Select(e => e.Description)));
    }
}
