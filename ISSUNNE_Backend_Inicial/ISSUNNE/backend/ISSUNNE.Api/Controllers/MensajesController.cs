using System.Security.Claims;
using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>
/// Los mensajes internos: una conversación por sede, entre sus administradores y los generales. Cada sede ve y escribe
/// en la suya; el administrador general, en todas.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class MensajesController(IssunneDbContext db) : ControllerBase
{
    /// <summary>Cuántos mensajes trae cada vez la conversación; los anteriores se piden aparte.</summary>
    public const int Cantidad = 50;
    public const int Largo = 2000;

    /// <summary>Las conversaciones del usuario, con el último mensaje y cuántos no leyó de cada una.</summary>
    [HttpGet]
    public async Task<ActionResult<MensajesResponse>> Listar(CancellationToken cancellationToken)
    {
        var sedes = await SedesAsync(cancellationToken);
        var usuarioId = UsuarioId;
        var ids = sedes.Select(s => s.SedeId).ToList();
        var leidos = await db.MensajesLeidos.AsNoTracking().Where(l => l.UsuarioId == usuarioId && ids.Contains(l.SedeId))
            .ToDictionaryAsync(l => l.SedeId, l => l.UltimoMensajeId, cancellationToken);
        var conversaciones = new List<ConversacionResponse>();
        foreach (var sede in sedes)
        {
            var hasta = leidos.GetValueOrDefault(sede.SedeId);
            var noLeidos = await db.Mensajes.CountAsync(
                m => m.SedeId == sede.SedeId && m.MensajeId > hasta && m.UsuarioId != usuarioId, cancellationToken);
            var ultimo = await db.Mensajes.AsNoTracking().Where(m => m.SedeId == sede.SedeId)
                .OrderByDescending(m => m.MensajeId).Take(1).ToListAsync(cancellationToken);
            conversaciones.Add(new ConversacionResponse(sede.Codigo, sede.Nombre, noLeidos,
                (await DescribirAsync(ultimo, cancellationToken)).SingleOrDefault()));
        }
        // Primero la que tiene el mensaje más reciente.
        conversaciones = [.. conversaciones.OrderByDescending(c => c.Ultimo?.Id ?? 0)];
        return Ok(new MensajesResponse(conversaciones.Sum(c => c.NoLeidos), conversaciones));
    }

    /// <summary>Los últimos mensajes de la conversación de una sede. Sin antesDe, la da por leída.</summary>
    /// <param name="antesDe">Para ver los anteriores: el valor de "anteriores" de la respuesta.</param>
    [HttpGet("{sede}")]
    public async Task<ActionResult<ConversacionDetalleResponse>> Ver(string sede, [FromQuery] long? antesDe, CancellationToken cancellationToken)
    {
        if (await SedeAsync(sede, cancellationToken) is not { } s)
            return NotFound(new { mensaje = "No se encontró la conversación." });

        var consulta = db.Mensajes.AsNoTracking().Where(m => m.SedeId == s.SedeId);
        if (antesDe is not null) consulta = consulta.Where(m => m.MensajeId < antesDe);
        var pagina = await consulta.OrderByDescending(m => m.MensajeId).Take(Cantidad + 1).ToListAsync(cancellationToken);
        var hayMas = pagina.Count > Cantidad;
        var mensajes = pagina.Take(Cantidad).Reverse().ToList();
        if (antesDe is null && mensajes.Count > 0)
            await MarcarLeidosAsync(s.SedeId, mensajes[^1].MensajeId, cancellationToken);
        return Ok(new ConversacionDetalleResponse(s.Codigo, s.Nombre, await DescribirAsync(mensajes, cancellationToken),
            hayMas ? mensajes[0].MensajeId : null));
    }

    /// <summary>Escribe en la conversación de una sede. El texto va de 1 a 2000 caracteres.</summary>
    [HttpPost("{sede}")]
    public async Task<ActionResult<MensajeResponse>> Enviar(string sede, EnviarMensajeRequest request, CancellationToken cancellationToken)
    {
        if (await SedeAsync(sede, cancellationToken) is not { } s)
            return NotFound(new { mensaje = "No se encontró la conversación." });
        var texto = request.Texto?.Trim() ?? string.Empty;
        if (texto.Length == 0)
            return BadRequest(new { mensaje = "Escribí el mensaje.", errores = new { texto = "Escribí el mensaje." } });
        if (texto.Length > Largo)
            return BadRequest(new { mensaje = $"El mensaje puede tener hasta {Largo} caracteres.", errores = new { texto = $"Puede tener hasta {Largo} caracteres." } });

        var mensaje = new Mensaje { SedeId = s.SedeId, UsuarioId = UsuarioId, Fecha = DateTime.UtcNow, Texto = texto };
        db.Mensajes.Add(mensaje);
        await db.SaveChangesAsync(cancellationToken);
        // Lo que había antes ya lo vio al escribir.
        await MarcarLeidosAsync(s.SedeId, mensaje.MensajeId, cancellationToken);
        return Ok((await DescribirAsync([mensaje], cancellationToken)).Single());
    }

    private async Task MarcarLeidosAsync(short sedeId, long hasta, CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var leido = await db.MensajesLeidos.FindAsync([usuarioId, sedeId], cancellationToken);
        if (leido is null)
            db.MensajesLeidos.Add(new MensajeLeido { UsuarioId = usuarioId, SedeId = sedeId, UltimoMensajeId = hasta });
        else if (leido.UltimoMensajeId < hasta)
            leido.UltimoMensajeId = hasta;
        else
            return;
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Otra pestaña del mismo usuario la marcó al mismo tiempo.
            db.ChangeTracker.Clear();
        }
    }

    /// <summary>Con el nombre del autor y si es administrador general.</summary>
    private async Task<List<MensajeResponse>> DescribirAsync(IReadOnlyList<Mensaje> mensajes, CancellationToken cancellationToken)
    {
        if (mensajes.Count == 0) return [];
        var ids = mensajes.Select(m => m.UsuarioId).Distinct().ToList();
        var nombres = await db.Users.AsNoTracking().Where(u => ids.Contains(u.Id)).ToDictionaryAsync(u => u.Id, u => u.Nombre, cancellationToken);
        var generales = await (from ur in db.UserRoles
                               join r in db.Roles on ur.RoleId equals r.Id
                               where r.Name == Roles.Administrador && ids.Contains(ur.UserId)
                               select ur.UserId).ToListAsync(cancellationToken);
        var usuarioId = UsuarioId;
        return [.. mensajes.Select(m => new MensajeResponse(m.MensajeId, DateTime.SpecifyKind(m.Fecha, DateTimeKind.Utc), m.UsuarioId,
            nombres.GetValueOrDefault(m.UsuarioId, "Usuario"), generales.Contains(m.UsuarioId), m.UsuarioId == usuarioId, m.Texto))];
    }

    /// <summary>Las sedes del usuario, en el orden de siempre.</summary>
    private async Task<List<Sede>> SedesAsync(CancellationToken cancellationToken)
    {
        var codigos = Roles.SedesDe(User).ToList();
        var sedes = await db.Sedes.AsNoTracking().Where(s => codigos.Contains(s.Codigo)).ToListAsync(cancellationToken);
        return [.. sedes.OrderBy(s => codigos.IndexOf(s.Codigo))];
    }

    /// <summary>Null si no es una sede del usuario.</summary>
    private async Task<Sede?> SedeAsync(string codigo, CancellationToken cancellationToken) =>
        (await SedesAsync(cancellationToken)).FirstOrDefault(s => s.Codigo.Equals(codigo.Trim(), StringComparison.OrdinalIgnoreCase));

    private long UsuarioId => long.Parse(User.FindFirstValue("sub")!);
}
