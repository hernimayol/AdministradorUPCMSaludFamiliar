using System.Globalization;
using System.Security.Claims;
using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.Reportes;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>Reportes en PDF, de las sedes del usuario.</summary>
[ApiController]
[Route("api/reportes")]
[Authorize(Roles = Roles.CualquierSede)]
public class ReportesController(IssunneDbContext db) : ControllerBase
{
    /// <summary>Un período puede abarcar hasta 3 años, para que el reporte no sea interminable.</summary>
    public const int MesesMaximos = 36;

    /// <summary>
    /// Los indicadores del período en PDF: una sección por sede, con los mismos datos que los gráficos. Solo cantidades,
    /// sin datos de pacientes. Queda registrado en la auditoría como una exportación.
    /// </summary>
    /// <param name="sede">CORRIENTES o CHACO. Sin indicarla, todas las del usuario.</param>
    /// <param name="programa">UPCM o SALUD_FAMILIAR. Sin indicarlo, los dos.</param>
    /// <param name="desde">El primer mes, como "2026-01". Sin indicarlo, enero del año en curso.</param>
    /// <param name="hasta">El último mes, incluido. Sin indicarlo, el mes en curso.</param>
    [HttpGet("indicadores")]
    [ProducesResponseType(typeof(FileContentResult), StatusCodes.Status200OK, "application/pdf")]
    public async Task<IActionResult> Indicadores([FromQuery] string? sede, [FromQuery] string? programa,
        [FromQuery] string? desde, [FromQuery] string? hasta, CancellationToken cancellationToken)
    {
        var errores = new Dictionary<string, string>();
        var sedes = Roles.SedesDe(User).ToList();
        if (!string.IsNullOrWhiteSpace(sede))
        {
            var codigo = sede.Trim().ToUpperInvariant();
            if (!Roles.DeSede.Contains(codigo)) errores["sede"] = "La sede tiene que ser CORRIENTES o CHACO.";
            else if (!sedes.Contains(codigo))
                return StatusCode(StatusCodes.Status403Forbidden, new { mensaje = "No tenés permiso para ver los datos de esa sede." });
            else sedes = [codigo];
        }
        List<string> programas = [ReporteIndicadores.Upcm, ReporteIndicadores.SaludFamiliar];
        if (!string.IsNullOrWhiteSpace(programa))
        {
            var codigo = programa.Trim().ToUpperInvariant();
            if (!programas.Contains(codigo)) errores["programa"] = "El programa tiene que ser UPCM o SALUD_FAMILIAR.";
            else programas = [codigo];
        }
        var hoy = DateOnly.FromDateTime(DateTime.Today);
        var inicio = LeerMes(desde, new DateOnly(hoy.Year, 1, 1), "desde", errores);
        var fin = LeerMes(hasta, new DateOnly(hoy.Year, hoy.Month, 1), "hasta", errores);
        if (!errores.ContainsKey("desde") && !errores.ContainsKey("hasta"))
        {
            if (inicio > fin) errores["hasta"] = "El último mes no puede ser anterior al primero.";
            else if ((fin.Year - inicio.Year) * 12 + fin.Month - inicio.Month + 1 > MesesMaximos)
                errores["hasta"] = $"El período puede abarcar hasta {MesesMaximos} meses.";
        }
        if (errores.Count > 0) return BadRequest(new { mensaje = "Revisá los datos del reporte.", errores });

        var datos = await Data.Indicadores.CalcularAsync(db, sedes, cancellationToken);
        var nombres = await db.Sedes.AsNoTracking().Where(s => sedes.Contains(s.Codigo))
            .ToDictionaryAsync(s => s.Codigo, s => s.Nombre, cancellationToken);
        var id = long.Parse(User.FindFirstValue("sub")!);
        var usuario = await db.Users.AsNoTracking().Where(u => u.Id == id).Select(u => new { u.Nombre, u.Email }).SingleAsync(cancellationToken);
        // En el orden de siempre: Corrientes y después Chaco.
        var deLasSedes = Roles.DeSede.Where(sedes.Contains).Select(s => (s, nombres.GetValueOrDefault(s, s))).ToList();
        var pdf = ReporteIndicadores.Generar(datos, new OpcionesReporte(deLasSedes, programas, inicio, fin,
            $"{usuario.Nombre} ({usuario.Email})", DateTime.Now));

        // Salen del sistema cantidades de la sede: queda registrado quién las descargó.
        await db.RegistrarConsultaAsync("EXPORTACION", "Indicadores", "-", new
        {
            Reporte = "Indicadores en PDF", Sedes = string.Join(", ", sedes), Programas = string.Join(", ", programas),
            Desde = inicio.ToString("yyyy-MM"), Hasta = fin.ToString("yyyy-MM")
        }, cancellationToken, sedes.Count == 1 ? sedes[0] : null);
        var nombre = $"ISSUNNE indicadores {string.Join(" y ", deLasSedes.Select(s => s.Item2))} {inicio:yyyy-MM} a {fin:yyyy-MM}.pdf";
        return File(pdf, "application/pdf", nombre);
    }

    private static DateOnly LeerMes(string? texto, DateOnly porDefecto, string campo, Dictionary<string, string> errores)
    {
        if (string.IsNullOrWhiteSpace(texto)) return porDefecto;
        if (DateOnly.TryParseExact(texto.Trim(), "yyyy-MM", CultureInfo.InvariantCulture, DateTimeStyles.None, out var mes) && mes.Year >= 2000)
            return mes;
        errores[campo] = "El mes tiene que tener el formato aaaa-mm, por ejemplo 2026-03.";
        return porDefecto;
    }
}
