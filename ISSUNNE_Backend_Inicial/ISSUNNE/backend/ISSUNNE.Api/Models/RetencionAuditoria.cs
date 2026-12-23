namespace ISSUNNE.Api.Models;

/// <summary>
/// Cuántos años se guarda una acción de la auditoría. Una vez por día (ver <see cref="Data.TareasDiarias"/>), <see cref="Data.DepuradorAuditoria"/> borra lo
/// que pasó el plazo y avisa con una notificación. Una acción que no está en la tabla no vence nunca.
/// </summary>
public class RetencionAuditoria
{
    public string Accion { get; set; } = string.Empty;
    public short Anios { get; set; }
}
