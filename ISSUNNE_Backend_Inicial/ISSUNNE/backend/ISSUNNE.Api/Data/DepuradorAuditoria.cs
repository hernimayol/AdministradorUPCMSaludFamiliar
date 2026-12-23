using System.Globalization;
using System.Text.Json;
using ISSUNNE.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Data;

/// <summary>
/// Borra los registros de la auditoría que pasaron el plazo de <see cref="RetencionAuditoria"/>. Deja asentado cuántos
/// borró de cada acción, y avisa al administrador general con una notificación. Si algo falla, no borra nada.
/// </summary>
public class DepuradorAuditoria(IssunneDbContext db)
{
    public const string Accion = "DEPURACION";
    private static readonly CultureInfo Argentina = CultureInfo.GetCultureInfo("es-AR");

    /// <returns>Cuántos registros borró.</returns>
    public async Task<int> DepurarAsync(CancellationToken cancellationToken)
    {
        // La columna guarda segundos: así el registro nuevo tiene la misma fecha que se usó para comparar.
        var ahora = DateTime.UtcNow;
        ahora = ahora.AddTicks(-(ahora.Ticks % TimeSpan.TicksPerSecond));
        var plazos = await db.RetencionAuditoria.AsNoTracking().OrderByDescending(r => r.Anios).ThenBy(r => r.Accion).ToListAsync(cancellationToken);

        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        var borrados = new List<(RetencionAuditoria Plazo, DateTime AntesDe, int Cantidad)>();
        foreach (var plazo in plazos)
        {
            var antesDe = ahora.AddYears(-plazo.Anios);
            // Directo en la base, sin pasar por la auditoría: lo que queda asentado es el registro de abajo.
            var cantidad = await db.Auditoria.Where(a => a.Accion == plazo.Accion && a.Fecha < antesDe).ExecuteDeleteAsync(cancellationToken);
            if (cantidad > 0)
                borrados.Add((plazo, antesDe, cantidad));
        }
        if (borrados.Count == 0)
            return 0;

        var total = borrados.Sum(b => b.Cantidad);
        db.Auditoria.Add(new RegistroAuditoria
        {
            Entidad = "Auditoria", EntidadId = "-", Accion = Accion, Fecha = ahora,
            Detalle = JsonSerializer.Serialize(borrados.ToDictionary(b => b.Plazo.Accion,
                b => $"{b.Cantidad} {(b.Cantidad == 1 ? "anterior" : "anteriores")} al {Dia(b.AntesDe)}"))
        });
        db.Notificaciones.Add(new Notificacion
        {
            Fecha = ahora, Tipo = TiposNotificacion.AuditoriaDepurada, Enlace = "/auditoria",
            Titulo = "Se borraron registros vencidos de la auditoría",
            Mensaje = (total == 1
                    ? "Se borró 1 registro que pasó el plazo en que se guarda: "
                    : $"Se borraron {total} registros que pasaron el plazo en que se guardan: ")
                + string.Join("; ", borrados.Select(b =>
                    $"{LectorAuditoria.Columna("Auditoria", b.Plazo.Accion).ToLowerInvariant()}, {b.Cantidad} de más de {b.Plazo.Anios} {(b.Plazo.Anios == 1 ? "año" : "años")}"))
                + "."
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        return total;
    }

    private static string Dia(DateTime utc) =>
        TimeZoneInfo.ConvertTimeFromUtc(utc, LectorAuditoria.Zona).ToString("dd/MM/yyyy", Argentina);
}

/// <summary>Ejecuta <see cref="DepuradorAuditoria"/> al poco de arrancar la API, y después una vez por día.</summary>
public class DepuracionDiaria(IServiceScopeFactory servicios, IConfiguration configuracion, ILogger<DepuracionDiaria> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Para no demorar el arranque.
            await Task.Delay(TimeSpan.FromSeconds(configuracion.GetValue("Auditoria:EsperaInicialSegundos", 60)), stoppingToken);
            using var temporizador = new PeriodicTimer(TimeSpan.FromDays(1));
            do
            {
                try
                {
                    using var alcance = servicios.CreateScope();
                    var borrados = await alcance.ServiceProvider.GetRequiredService<DepuradorAuditoria>().DepurarAsync(stoppingToken);
                    if (borrados > 0)
                        logger.LogInformation("Se borraron {Cantidad} registros vencidos de la auditoría.", borrados);
                }
                catch (Exception e) when (e is not OperationCanceledException)
                {
                    // Se vuelve a intentar al día siguiente.
                    logger.LogError(e, "No se pudieron borrar los registros vencidos de la auditoría.");
                }
            } while (await temporizador.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // La API se está cerrando.
        }
    }
}
