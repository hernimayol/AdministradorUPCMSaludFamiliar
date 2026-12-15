namespace ISSUNNE.Api.Models;

public class PacientePrograma
{
    public long PacienteProgramaId { get; set; }
    public long PacienteId { get; set; }
    public short ProgramaId { get; set; }
    public short SedeId { get; set; }
    public DateTime? FechaIngreso { get; set; }
    public DateTime? FechaEgreso { get; set; }
    public string Estado { get; set; } = "ACTIVO";
    public string? CodigoOrigen { get; set; }
    public string? Observaciones { get; set; }
    public Paciente Paciente { get; set; } = null!;
    public Programa Programa { get; set; } = null!;
    public Sede Sede { get; set; } = null!;
}
