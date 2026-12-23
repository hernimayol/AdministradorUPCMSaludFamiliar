namespace ISSUNNE.Api.DTOs;

/// <param name="NoLeidas">Cuántas de las que ve el usuario no leyó todavía, aunque no estén en la lista.</param>
/// <param name="Notificaciones">Las más nuevas primero, hasta 30.</param>
public record NotificacionesResponse(int NoLeidas, IReadOnlyList<NotificacionResponse> Notificaciones);

/// <param name="Fecha">En UTC.</param>
/// <param name="Sede">Null si es para el administrador general.</param>
public record NotificacionResponse(long Id, DateTime Fecha, string Tipo, string Titulo, string Mensaje, string? Enlace, string? Sede, bool Leida);

/// <param name="Ids">Las que se leyeron. Vacío o null: todas las que ve el usuario.</param>
public record LeerNotificacionesRequest(long[]? Ids);
