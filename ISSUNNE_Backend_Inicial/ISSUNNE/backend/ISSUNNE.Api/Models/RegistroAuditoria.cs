namespace ISSUNNE.Api.Models;

/// <summary>Quién cambió o consultó qué, y cuándo. Los cambios se registran solos al guardar: ver <see cref="Data.Auditor"/>.</summary>
public class RegistroAuditoria
{
    public long AuditoriaId { get; set; }
    /// <summary>Quien hizo el cambio o la consulta. Null si lo hizo la API sin una sesión iniciada.</summary>
    public long? UsuarioId { get; set; }
    /// <summary>Nombre de la tabla.</summary>
    public string Entidad { get; set; } = string.Empty;
    public string EntidadId { get; set; } = string.Empty;
    /// <summary>
    /// ALTA, MODIFICACION, BAJA, CONSULTA (una ficha), BUSQUEDA (una lista), EXPORTACION, o DEPURACION: cuando se
    /// borraron los registros vencidos (ver <see cref="Data.DepuradorAuditoria"/>).
    /// </summary>
    public string Accion { get; set; } = string.Empty;
    public DateTime Fecha { get; set; }
    /// <summary>JSON con los valores. En una modificación, solo los campos que cambiaron. En una búsqueda, lo buscado y los Id encontrados.</summary>
    public string? Detalle { get; set; }
    /// <summary>
    /// De qué sede es. En los datos personales, que son compartidos, la de quien los vio o los cambió.
    /// Null si esa persona trabaja en las dos, o si no es de ninguna (los usuarios).
    /// </summary>
    public short? SedeId { get; set; }
    public long? PacienteId { get; set; }
}
