namespace ISSUNNE.Api.Models;

public class Paciente
{
    public long PacienteId { get; set; }
    public string? DNI { get; set; }
    public bool DNIValidado { get; set; }
    public string Nombre { get; set; } = string.Empty;
    public string? Apellido { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    public string? Sexo { get; set; }
    public string? Telefono { get; set; }
    public string? Email { get; set; }
    public string? ObservacionesIdentidad { get; set; }
    public DateTime FechaAlta { get; set; }
    public bool Activo { get; set; }
    public ICollection<PacientePrograma> Programas { get; set; } = new List<PacientePrograma>();
}
