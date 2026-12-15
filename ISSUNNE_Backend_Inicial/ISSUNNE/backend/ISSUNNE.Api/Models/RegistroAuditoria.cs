namespace ISSUNNE.Api.Models;

/// <summary>Quién cambió qué y cuándo. Se completa solo al guardar: ver <see cref="Data.Auditor"/>.</summary>
public class RegistroAuditoria
{
    public long AuditoriaId { get; set; }
    /// <summary>Quien hizo el cambio. Null si lo hizo la API sin una sesión iniciada.</summary>
    public long? UsuarioId { get; set; }
    /// <summary>Nombre de la tabla.</summary>
    public string Entidad { get; set; } = string.Empty;
    public string EntidadId { get; set; } = string.Empty;
    /// <summary>ALTA, MODIFICACION o BAJA.</summary>
    public string Accion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    /// <summary>JSON con los valores. En una modificación, solo los campos que cambiaron.</summary>
    public string? Detalle { get; set; }
}
