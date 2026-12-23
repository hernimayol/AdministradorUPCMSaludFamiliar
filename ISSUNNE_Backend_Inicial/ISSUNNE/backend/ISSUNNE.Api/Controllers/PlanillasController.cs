using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>Descarga de la planilla única: vacía para completar, o con los datos de una sede.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class PlanillasController(IssunneDbContext db) : ControllerBase
{
    private const string Excel = "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet";

    [HttpGet("vacia")]
    public FileContentResult Vacia() => File(Exportador.Vacia(), Excel, "ISSUNNE planilla vacía.xlsx");

    /// <summary>Qué datos tiene la ficha, para armar los formularios.</summary>
    [HttpGet("columnas")]
    public ColumnasFichaResponse Columnas() => Ficha.Columnas();

    /// <summary>Una sede por archivo: es el mismo formato que se importa.</summary>
    [HttpGet("exportar")]
    public async Task<IActionResult> Exportar([FromQuery] string? sede, CancellationToken cancellationToken)
    {
        var sedesUsuario = Roles.SedesDe(User);
        var codigo = string.IsNullOrWhiteSpace(sede)
            ? (sedesUsuario.Count == 1 ? sedesUsuario.Single() : null)
            : sede.Trim().ToUpperInvariant();
        if (codigo is null || !Roles.DeSede.Contains(codigo))
            return BadRequest(new { mensaje = "Indicá la sede: CORRIENTES o CHACO." });
        if (!sedesUsuario.Contains(codigo))
            return StatusCode(StatusCodes.Status403Forbidden, new { mensaje = "No tenés permiso para exportar datos de esa sede." });

        var vinculos = await db.PacienteProgramas.AsNoTracking().Where(v => v.Sede.Codigo == codigo)
            .Include(v => v.Paciente).Include(v => v.Programa)
            .Include(v => v.RegistroUpcm!.Factores)
            .Include(v => v.RegistroUpcm!.Atenciones)
            .Include(v => v.RegistroUpcm!.Seguimientos)
            .Include(v => v.RegistroUpcm!.Gastos)
            .Include(v => v.RegistroSaludFamiliar!.Gastos)
            .Include(v => v.RegistroSaludFamiliar!.Atenciones)
            .Include(v => v.RegistroSaludFamiliar!.Familiares)
            .Include(v => v.Derivaciones)
            .OrderBy(v => v.Paciente.Apellido).ThenBy(v => v.Paciente.Nombre).ThenBy(v => v.PacienteProgramaId)
            .AsSplitQuery().ToListAsync(cancellationToken);
        var archivo = Exportador.Exportar(vinculos, await db.TiposDeGastoAsync([codigo], cancellationToken));
        // Salen del sistema los datos de toda la sede: queda registrado quién los descargó y de qué pacientes.
        await db.RegistrarConsultaAsync("EXPORTACION", "Pacientes", "-",
            new { sede = codigo, pacientes = vinculos.Select(v => v.PacienteId).Distinct() }, cancellationToken, codigo);
        return File(archivo, Excel, $"ISSUNNE {codigo} {DateTime.Today:yyyy-MM-dd}.xlsx");
    }
}
