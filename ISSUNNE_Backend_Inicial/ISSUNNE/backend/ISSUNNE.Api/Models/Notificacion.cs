namespace ISSUNNE.Api.Models;

/// <summary>Un aviso del sistema para los administradores. No se audita: lo crea la API, no un usuario.</summary>
public class Notificacion
{
    public long NotificacionId { get; set; }
    public DateTime Fecha { get; set; }
    /// <summary>Qué la generó, para que la pantalla la pueda distinguir. Ver <see cref="TiposNotificacion"/>.</summary>
    public string Tipo { get; set; } = string.Empty;
    public string Titulo { get; set; } = string.Empty;
    public string Mensaje { get; set; } = string.Empty;
    /// <summary>La pantalla donde se ve el detalle, como "/auditoria".</summary>
    public string? Enlace { get; set; }
    /// <summary>Con sede, la ven esa sede y el administrador general. Sin sede, solo el administrador general.</summary>
    public short? SedeId { get; set; }
}

/// <summary>Que un usuario ya leyó una notificación.</summary>
public class NotificacionLeida
{
    public long NotificacionId { get; set; }
    public long UsuarioId { get; set; }
    public DateTime Fecha { get; set; }
}

public static class TiposNotificacion
{
    public const string AuditoriaDepurada = "AUDITORIA_DEPURADA";
    public const string UnSoloAdministrador = "UN_SOLO_ADMINISTRADOR";
}
