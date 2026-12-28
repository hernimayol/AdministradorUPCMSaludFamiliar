namespace ISSUNNE.Api.Data;

/// <summary>
/// Lo que la API hace sola al poco de arrancar, y después una vez por día: borrar los registros vencidos de la
/// auditoría, avisar si queda un solo administrador general, y avisar de los turnos de mañana, los próximos controles
/// que faltan cargar y las HbA1c vencidas. Si una falla, queda en el log y las demás se hacen igual.
/// </summary>
public class TareasDiarias(IServiceScopeFactory servicios, IConfiguration configuracion, ILogger<TareasDiarias> logger) : BackgroundService
{
    protected override async Task ExecuteAsync(CancellationToken stoppingToken)
    {
        try
        {
            // Para no demorar el arranque.
            await Task.Delay(TimeSpan.FromSeconds(configuracion.GetValue("TareasDiarias:EsperaInicialSegundos", 60)), stoppingToken);
            using var temporizador = new PeriodicTimer(TimeSpan.FromDays(1));
            do
            {
                await HacerAsync("borrar los registros vencidos de la auditoría", async (alcance) =>
                {
                    var borrados = await alcance.GetRequiredService<DepuradorAuditoria>().DepurarAsync(stoppingToken);
                    if (borrados > 0)
                        logger.LogInformation("Se borraron {Cantidad} registros vencidos de la auditoría.", borrados);
                }, stoppingToken);
                await HacerAsync("revisar cuántos administradores generales hay",
                    (alcance) => alcance.GetRequiredService<AvisoAdministradores>().RevisarAsync(stoppingToken), stoppingToken);
                await HacerAsync("avisar de los turnos y las HbA1c vencidas",
                    (alcance) => alcance.GetRequiredService<Avisos>().RevisarAsync(stoppingToken), stoppingToken);
            } while (await temporizador.WaitForNextTickAsync(stoppingToken));
        }
        catch (OperationCanceledException)
        {
            // La API se está cerrando.
        }
    }

    private async Task HacerAsync(string tarea, Func<IServiceProvider, Task> hacer, CancellationToken stoppingToken)
    {
        try
        {
            using var alcance = servicios.CreateScope();
            await hacer(alcance.ServiceProvider);
        }
        catch (Exception e) when (e is not OperationCanceledException || !stoppingToken.IsCancellationRequested)
        {
            // Se vuelve a intentar al día siguiente.
            logger.LogError(e, "No se pudo {Tarea}.", tarea);
        }
    }
}
