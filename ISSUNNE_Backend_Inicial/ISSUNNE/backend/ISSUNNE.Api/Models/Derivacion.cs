namespace ISSUNNE.Api.Models;

/// <summary>Un turno con otro profesional o programa. Pertenece al programa y la sede que derivan.</summary>
public class Derivacion
{
    public long DerivacionId { get; set; }
    public long PacienteProgramaId { get; set; }
    /// <summary>"Nutrición", "Oftalmología", "UPCM"... Texto libre: la pantalla sugiere los más comunes.</summary>
    public string Profesion { get; set; } = string.Empty;
    public DateTime FechaTurno { get; set; }
    /// <summary>Null: todavía no se sabe.</summary>
    public bool? Asistio { get; set; }
}
