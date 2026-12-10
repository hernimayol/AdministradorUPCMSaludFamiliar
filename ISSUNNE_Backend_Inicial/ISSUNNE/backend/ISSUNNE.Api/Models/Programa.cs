namespace ISSUNNE.Api.Models;

public class Programa
{
    public short ProgramaId { get; set; }
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; }
    public ICollection<PacientePrograma> Pacientes { get; set; } = new List<PacientePrograma>();
}
