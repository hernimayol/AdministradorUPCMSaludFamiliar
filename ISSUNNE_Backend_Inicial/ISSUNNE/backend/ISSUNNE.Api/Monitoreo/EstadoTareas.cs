using Microsoft.Extensions.Diagnostics.HealthChecks;

namespace ISSUNNE.Api.Monitoreo;

/// <summary>Cuándo terminó la última vuelta de las tareas diarias y cuáles fallaron, para /api/health.</summary>
public class EstadoTareas
{
    private readonly Lock candado = new();
    private (DateTimeOffset Cuando, IReadOnlyList<string> Fallidas)? ultima;

    public (DateTimeOffset Cuando, IReadOnlyList<string> Fallidas)? Ultima
    {
        get { lock (candado) return ultima; }
    }

    public void Terminar(DateTimeOffset cuando, IReadOnlyList<string> fallidas)
    {
        lock (candado) ultima = (cuando, fallidas);
    }
}

/// <summary>
/// Las tareas diarias andan si la última vuelta fue hace menos de un día (con margen) y no falló ninguna. Si no, la API
/// sigue funcionando: queda "con problemas", no caída.
/// </summary>
public class ChequeoTareasDiarias(EstadoTareas estado) : IHealthCheck
{
    public static readonly TimeSpan Margen = TimeSpan.FromHours(26);

    public Task<HealthCheckResult> CheckHealthAsync(HealthCheckContext context, CancellationToken ct = default)
    {
        var ultima = estado.Ultima;
        if (ultima is null)
            return Task.FromResult(HealthCheckResult.Healthy("Todavía no corrieron desde que arrancó la API."));
        var (cuando, fallidas) = ultima.Value;
        var fecha = cuando.ToString("yyyy-MM-ddTHH:mm:ssZ");
        if (DateTimeOffset.UtcNow - cuando > Margen)
            return Task.FromResult(HealthCheckResult.Degraded($"No corren desde {fecha}."));
        if (fallidas.Count > 0)
            return Task.FromResult(HealthCheckResult.Degraded($"El {fecha} no se pudo: {string.Join("; ", fallidas)}."));
        return Task.FromResult(HealthCheckResult.Healthy($"Última vez: {fecha}."));
    }
}
