using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISSUNNE.Api.Controllers;

/// <summary>Los próximos turnos de los pacientes activos. Cada usuario ve solo los de sus sedes.</summary>
[ApiController]
[Route("api/turnos")]
[Authorize(Roles = Roles.CualquierSede)]
public class TurnosController(IssunneDbContext db) : ControllerBase
{
    public const int MaximoDias = 90;

    /// <summary>
    /// Los turnos de hoy y de los próximos días: el próximo control de UPCM, el próximo turno de Salud Familiar y las
    /// derivaciones sin asistencia indicada. También los pacientes de UPCM a los que les falta cargar el próximo control.
    /// </summary>
    /// <param name="dias">Cuántos días hacia adelante, de 0 (solo hoy) a 90. Si no se indica, 30.</param>
    [HttpGet]
    public async Task<ActionResult<TurnosResponse>> Obtener([FromQuery] int? dias, CancellationToken cancellationToken)
    {
        if (dias is < 0 or > MaximoDias)
            return BadRequest(new { mensaje = $"Los días tienen que estar entre 0 y {MaximoDias}." });
        var sedes = Roles.SedesDe(User).ToList();
        var hoy = DateTime.Today;
        var proximos = await Turnos.ProximosAsync(db, sedes, hoy, hoy.AddDays(dias ?? 30), cancellationToken);
        var sinProximo = await Turnos.SinProximoControlAsync(db, sedes, cancellationToken);

        // Muestra datos personales: queda registrado quiénes se vieron.
        await db.RegistrarConsultaAsync("BUSQUEDA", "Pacientes", "-", new
        {
            listado = "Turnos",
            pacientes = proximos.Select(t => t.PacienteId).Concat(sinProximo.Select(p => p.PacienteId)).Distinct()
        }, cancellationToken);
        return Ok(new TurnosResponse(proximos, sinProximo));
    }
}
