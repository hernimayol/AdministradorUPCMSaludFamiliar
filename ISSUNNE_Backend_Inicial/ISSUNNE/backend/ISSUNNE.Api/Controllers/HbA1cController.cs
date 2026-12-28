using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISSUNNE.Api.Controllers;

/// <summary>Los pacientes de UPCM a los que les toca repetir la HbA1c. Cada usuario ve solo los de sus sedes.</summary>
[ApiController]
[Route("api/hba1c")]
[Authorize(Roles = Roles.CualquierSede)]
public class HbA1cController(IssunneDbContext db) : ControllerBase
{
    /// <summary>
    /// Los activos con la HbA1c vencida, que vence en los próximos 30 días, o que tienen DM2 y nunca se midieron (o la
    /// última no tiene fecha). Primero las vencidas, de la más atrasada a la menos.
    /// </summary>
    /// <param name="sede">Opcional: solo esa sede, si es una del usuario.</param>
    [HttpGet("pendientes")]
    public async Task<ActionResult<IReadOnlyList<HbA1cPendienteResponse>>> Pendientes(
        [FromQuery] string? sede, CancellationToken cancellationToken)
    {
        var sedes = Roles.SedesDe(User).ToList();
        if (!string.IsNullOrWhiteSpace(sede))
        {
            if (sedes.FirstOrDefault(s => s.Equals(sede.Trim(), StringComparison.OrdinalIgnoreCase)) is not { } codigo)
                return NotFound(new { mensaje = "No se encontró la sede." });
            sedes = [codigo];
        }
        var lista = await PendientesHbA1c.ListarAsync(db, sedes, DateTime.Today, cancellationToken);

        // La lista muestra datos personales: queda registrado quiénes se vieron.
        await db.RegistrarConsultaAsync("BUSQUEDA", "Pacientes", "-",
            new { listado = "HbA1c para repetir", sede = sede is null ? null : sedes[0], pacientes = lista.Select(p => p.PacienteId) },
            cancellationToken);
        return Ok(lista);
    }
}
