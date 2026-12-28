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
    /// <summary>Para no repetir un aviso: con el mismo tipo y la misma clave hay uno solo. Null en los que no se repiten.</summary>
    public string? Clave { get; set; }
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
    /// <summary>Un turno de mañana o de hoy: un próximo control, un próximo turno o una derivación.</summary>
    public const string TurnoProximo = "TURNO_PROXIMO";
    /// <summary>Pacientes de UPCM con 2 atenciones o más sin el próximo control cargado. Uno por sede.</summary>
    public const string SinProximoControl = "SIN_PROXIMO_CONTROL";
    /// <summary>Pacientes de UPCM con la HbA1c vencida. Uno por sede.</summary>
    public const string HbA1cVencidas = "HBA1C_VENCIDAS";
    /// <summary>Una importación sin confirmar con filas observadas. Uno por importación.</summary>
    public const string ImportacionConErrores = "IMPORTACION_CON_ERRORES";
    /// <summary>Una cuenta se bloqueó por contraseñas incorrectas. Solo lo ve el administrador general.</summary>
    public const string CuentaBloqueada = "CUENTA_BLOQUEADA";
}
