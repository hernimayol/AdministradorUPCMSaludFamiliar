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
/// Los avisos del sistema. Cada sede ve los suyos; el administrador general, todos, también los que no son de ninguna
/// sede. Cada usuario marca cuáles leyó.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class NotificacionesController(IssunneDbContext db) : ControllerBase
{
    private const int Cantidad = 30;

    [HttpGet]
    public async Task<ActionResult<NotificacionesResponse>> Listar(CancellationToken cancellationToken) =>
        Ok(await ResponderAsync(cancellationToken));

    [HttpPost("leidas")]
    public async Task<ActionResult<NotificacionesResponse>> Leer(LeerNotificacionesRequest request, CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var noLeidas = Visibles().Where(n => !db.NotificacionesLeidas.Any(l => l.NotificacionId == n.NotificacionId && l.UsuarioId == usuarioId));
        if (request.Ids is { Length: > 0 } ids)
            noLeidas = noLeidas.Where(n => ids.Contains(n.NotificacionId));
        var ahora = DateTime.UtcNow;
        foreach (var id in await noLeidas.Select(n => n.NotificacionId).ToListAsync(cancellationToken))
            db.NotificacionesLeidas.Add(new NotificacionLeida { NotificacionId = id, UsuarioId = usuarioId, Fecha = ahora });
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException)
        {
            // Otra pestaña del mismo usuario la marcó al mismo tiempo: ya está leída.
            db.ChangeTracker.Clear();
        }
        return Ok(await ResponderAsync(cancellationToken));
    }

    private async Task<NotificacionesResponse> ResponderAsync(CancellationToken cancellationToken)
    {
        var usuarioId = UsuarioId;
        var visibles = Visibles();
        var noLeidas = await visibles.CountAsync(n => !db.NotificacionesLeidas.Any(l => l.NotificacionId == n.NotificacionId && l.UsuarioId == usuarioId), cancellationToken);
        var sedes = await db.Sedes.AsNoTracking().ToDictionaryAsync(s => s.SedeId, s => s.Codigo, cancellationToken);
        var lista = await visibles.OrderByDescending(n => n.NotificacionId).Take(Cantidad)
            .Select(n => new { n, Leida = db.NotificacionesLeidas.Any(l => l.NotificacionId == n.NotificacionId && l.UsuarioId == usuarioId) })
            .ToListAsync(cancellationToken);
        return new NotificacionesResponse(noLeidas, lista.Select(x => new NotificacionResponse(x.n.NotificacionId,
            DateTime.SpecifyKind(x.n.Fecha, DateTimeKind.Utc), x.n.Tipo, x.n.Titulo, x.n.Mensaje, x.n.Enlace,
            x.n.SedeId is { } sede ? sedes.GetValueOrDefault(sede) : null, x.Leida)).ToList());
    }

    private IQueryable<Notificacion> Visibles()
    {
        var notificaciones = db.Notificaciones.AsNoTracking();
        if (User.IsInRole(Roles.Administrador))
            return notificaciones;
        var sedes = Roles.SedesDe(User).ToList();
        var ids = db.Sedes.Where(s => sedes.Contains(s.Codigo)).Select(s => (short?)s.SedeId);
        return notificaciones.Where(n => n.SedeId != null && ids.Contains(n.SedeId));
    }

    private long UsuarioId => long.Parse(User.FindFirstValue("sub")!);
}
