using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;

namespace ISSUNNE.Api.Controllers;

/// <summary>Gastos y turnos de los dos programas, y metas de UPCM, ingresos, bajas y derivaciones, en las sedes del usuario.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class IndicadoresController(IssunneDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IndicadoresResponse>> Obtener(CancellationToken cancellationToken)
    {
        var sedes = Roles.SedesDe(User).ToList();
        return Ok(await Indicadores.CalcularAsync(db, sedes, cancellationToken));
    }
}
