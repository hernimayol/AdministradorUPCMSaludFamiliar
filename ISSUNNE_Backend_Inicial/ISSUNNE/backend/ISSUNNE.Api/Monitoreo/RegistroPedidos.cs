using System.Diagnostics;

namespace ISSUNNE.Api.Monitoreo;

/// <summary>
/// Una línea por pedido: método, ruta, respuesta, cuánto tardó y qué usuario lo hizo. No registra el cuerpo, los
/// parámetros de búsqueda (pueden tener nombres o DNIs) ni los encabezados (tienen el token).
/// </summary>
public class RegistroPedidos(RequestDelegate siguiente, ILogger<RegistroPedidos> logger)
{
    /// <summary>A partir de cuántos milisegundos un pedido queda registrado como lento.</summary>
    public const int LentoMs = 3000;

    public async Task InvokeAsync(HttpContext http)
    {
        var inicio = Stopwatch.GetTimestamp();
        try
        {
            await siguiente(http);
        }
        finally
        {
            var ms = Stopwatch.GetElapsedTime(inicio).TotalMilliseconds;
            var usuario = http.User.FindFirst("sub")?.Value;
            // En Application Insights, el usuario de cada pedido.
            if (usuario is not null)
                Activity.Current?.SetTag("enduser.id", usuario);
            var estado = http.Response.StatusCode;
            // Azure consulta /api/health cada minuto: no hace falta verlo salvo que falle.
            var nivel = estado >= 500 || ms >= LentoMs ? LogLevel.Warning
                : http.Request.Path.StartsWithSegments("/api/health") ? LogLevel.Debug
                : LogLevel.Information;
            logger.Log(nivel, "{Metodo} {Ruta} respondió {Estado} en {Milisegundos} ms (usuario {UsuarioId}){Lento}",
                http.Request.Method, http.Request.Path.Value, estado, Math.Round(ms), usuario ?? "-",
                ms >= LentoMs ? ": lento" : "");
        }
    }
}
