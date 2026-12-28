using System.Reflection;
using Microsoft.AspNetCore.Diagnostics.HealthChecks;
using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ISSUNNE.Api.Monitoreo;

/// <summary>
/// La respuesta de /api/health: si la API anda, si llega a la base y si las tareas diarias corren. Responde 503 solo
/// si no llega a la base; así Azure (o quien la vigile) sabe cuándo reiniciarla o avisar.
/// </summary>
public static class Salud
{
    public const string Base = "base";
    public const string TareasDiarias = "tareasDiarias";

    private static readonly string Version =
        typeof(Salud).Assembly.GetCustomAttribute<AssemblyInformationalVersionAttribute>()?.InformationalVersion ?? "?";

    public static HealthCheckOptions Opciones { get; } = new()
    {
        ResultStatusCodes =
        {
            [HealthStatus.Healthy] = StatusCodes.Status200OK,
            [HealthStatus.Degraded] = StatusCodes.Status200OK,
            [HealthStatus.Unhealthy] = StatusCodes.Status503ServiceUnavailable
        },
        ResponseWriter = (http, informe) => http.Response.WriteAsJsonAsync(new
        {
            estado = Texto(informe.Status),
            aplicacion = "ISSUNNE API",
            version = Version,
            comprobaciones = informe.Entries.ToDictionary(e => e.Key, e => new
            {
                estado = Texto(e.Value.Status),
                // Nunca el detalle del error: la respuesta es pública.
                detalle = e.Value.Description ?? (e.Value.Status == HealthStatus.Healthy ? null : "No responde.")
            })
        })
    };

    private static string Texto(HealthStatus estado) => estado switch
    {
        HealthStatus.Healthy => "OK",
        HealthStatus.Degraded => "CON PROBLEMAS",
        _ => "ERROR"
    };
}
