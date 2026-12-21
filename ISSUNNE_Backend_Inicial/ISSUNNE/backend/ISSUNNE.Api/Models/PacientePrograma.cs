namespace ISSUNNE.Api.Models;

public class PacientePrograma
{
    public const string Activo = "ACTIVO";
    /// <summary>Dejó el programa. Sus datos se conservan.</summary>
    public const string DeBaja = "INACTIVO";

    public long PacienteProgramaId { get; set; }
    public long PacienteId { get; set; }
    public short ProgramaId { get; set; }
    public short SedeId { get; set; }
    public DateTime? FechaIngreso { get; set; }
    public DateTime? FechaEgreso { get; set; }
    public string Estado { get; set; } = Activo;
    public string? CodigoOrigen { get; set; }
    /// <summary>El motivo de la baja. Null si está activo.</summary>
    public string? Observaciones { get; set; }
    public Paciente Paciente { get; set; } = null!;
    public Programa Programa { get; set; } = null!;
    public Sede Sede { get; set; } = null!;
    /// <summary>Solo si el programa es UPCM.</summary>
    public RegistroUpcm? RegistroUpcm { get; set; }
    /// <summary>Solo si el programa es Salud Familiar.</summary>
    public RegistroSaludFamiliar? RegistroSaludFamiliar { get; set; }
    public ICollection<Derivacion> Derivaciones { get; set; } = new List<Derivacion>();
}
