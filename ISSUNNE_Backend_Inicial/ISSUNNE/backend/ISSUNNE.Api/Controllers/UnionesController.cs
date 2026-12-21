using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>
/// Une dos fichas de la misma persona, cargada dos veces. Queda la de la ruta y la otra se borra. No se puede deshacer.
/// Un administrador de sede puede si las dos son solo de su sede. Si alguna se atiende en la otra, lo hace el general.
/// </summary>
[ApiController]
[Route("api/pacientes/{id:long}/unir/{otraId:long}")]
[Authorize(Roles = Roles.CualquierSede)]
public class UnionesController(IssunneDbContext db) : ControllerBase
{
    /// <summary>Qué pasaría al unirlas. No cambia nada.</summary>
    [HttpGet]
    public async Task<ActionResult<UnionResponse>> Revisar(long id, long otraId, CancellationToken cancellationToken)
    {
        var (union, error) = await Preparar(id, otraId, cancellationToken);
        if (union is null)
            return error!;
        var respuesta = new UnionResponse(union.Impedimento, union.Distintos, union.Programas);
        db.ChangeTracker.Clear();
        // Muestra datos de las dos.
        await db.RegistrarConsultaAsync("CONSULTA", "Pacientes", id.ToString(), null, cancellationToken);
        await db.RegistrarConsultaAsync("CONSULTA", "Pacientes", otraId.ToString(), null, cancellationToken);
        return Ok(respuesta);
    }

    [HttpPost]
    public async Task<ActionResult> Unir(long id, long otraId, CancellationToken cancellationToken)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        try
        {
            // Antes de leer: si dos personas unieran las mismas fichas a la vez, cada una podría borrar la que dejó la otra.
            await db.EsperarTurnoAsync(cancellationToken);
            var (union, error) = await Preparar(id, otraId, cancellationToken);
            if (union is null)
                return error!;
            if (union.Impedimento is not null)
                return Conflict(new { mensaje = union.Impedimento });
            await union.AplicarAsync(cancellationToken);
            await transaccion.CommitAsync(cancellationToken);
        }
        // 50000: no llegó el turno. 1205: la base cortó un bloqueo mutuo.
        catch (Exception e) when (e is DbUpdateException or SqlException { Number: 50000 or 1205 })
        {
            // Se deshizo todo. Por ejemplo, alguien cargó una atención en la ficha que se iba a borrar.
            return Conflict(new { mensaje = "Otra persona cambió alguna de las dos fichas al mismo tiempo. No se unieron: volvé a intentarlo." });
        }
        return NoContent();
    }

    private async Task<(UnionPacientes? Union, ActionResult? Error)> Preparar(long id, long otraId, CancellationToken cancellationToken)
    {
        if (id == otraId)
            return (null, BadRequest(new { mensaje = "Elegí dos fichas distintas." }));
        var fichas = await UnionPacientes.Completas(db.Pacientes.Where(p => p.PacienteId == id || p.PacienteId == otraId))
            .ToListAsync(cancellationToken);
        var sedes = Roles.SedesDe(User);
        if (fichas.Count(p => p.Programas.Any(v => sedes.Contains(v.Sede.Codigo))) < 2)
            return (null, NotFound(new { mensaje = "No se encontró el paciente." }));
        // Sin decir por qué: una sede no tiene que enterarse de que el paciente se atiende en la otra.
        if (fichas.SelectMany(p => p.Programas).Any(v => !sedes.Contains(v.Sede.Codigo)))
            return (null, StatusCode(StatusCodes.Status403Forbidden,
                new { mensaje = "Estas dos fichas solo las puede unir el administrador general." }));
        return (new UnionPacientes(db, fichas.Single(p => p.PacienteId == id), fichas.Single(p => p.PacienteId == otraId)), null);
    }
}
