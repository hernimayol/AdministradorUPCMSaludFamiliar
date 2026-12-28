using System.Diagnostics;
using Microsoft.AspNetCore.Diagnostics;

namespace ISSUNNE.Api.Monitoreo;

/// <summary>
/// Un error que ningún controlador manejó: queda en el registro con un código, y la respuesta le muestra el código al
/// usuario para que lo pueda pasar. Con ese código se encuentra el error en el registro (y en Application Insights, al
/// principio del identificador de la operación).
/// </summary>
public class ManejadorErrores(ILogger<ManejadorErrores> logger) : IExceptionHandler
{
    public async ValueTask<bool> TryHandleAsync(HttpContext http, Exception e, CancellationToken ct)
    {
        // Quien pidió se fue (cerró la pestaña o se cortó la conexión): no es un error de la API.
        if (e is OperationCanceledException && http.RequestAborted.IsCancellationRequested)
        {
            logger.LogInformation("Se canceló {Metodo} {Ruta} porque se cortó la conexión.", http.Request.Method, http.Request.Path);
            return true;
        }

        var codigo = CodigoDe(http);
        logger.LogError(Errores.ParaRegistrar(e), "Error inesperado {CodigoError} en {Metodo} {Ruta}.",
            codigo, http.Request.Method, http.Request.Path);
        http.Response.StatusCode = StatusCodes.Status500InternalServerError;
        await http.Response.WriteAsJsonAsync(new
        {
            mensaje = $"Ocurrió un error inesperado en el servidor. Si se repite, avisale a un administrador general con este código: {codigo}.",
            codigo
        }, ct);
        return true;
    }

    /// <summary>Los primeros 8 caracteres del identificador de la operación, para que sea fácil de dictar.</summary>
    internal static string CodigoDe(HttpContext http)
    {
        var traza = Activity.Current?.TraceId.ToHexString();
        return (string.IsNullOrEmpty(traza) || traza.All(c => c == '0') ? Guid.NewGuid().ToString("N") : traza)[..8].ToUpperInvariant();
    }
}
