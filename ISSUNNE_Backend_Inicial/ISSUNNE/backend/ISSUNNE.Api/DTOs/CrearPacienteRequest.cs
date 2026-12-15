using System.ComponentModel.DataAnnotations;

namespace ISSUNNE.Api.DTOs;

public class CrearPacienteRequest
{
    [Required, StringLength(120, MinimumLength = 2)]
    public string Nombre { get; set; } = string.Empty;
    [StringLength(120)] public string? Apellido { get; set; }
    [StringLength(20)] public string? DNI { get; set; }
    public bool DNIValidado { get; set; }
    public DateTime? FechaNacimiento { get; set; }
    [StringLength(30)] public string? Sexo { get; set; }
    [StringLength(40)] public string? Telefono { get; set; }
    [EmailAddress, StringLength(254)] public string? Email { get; set; }
    [StringLength(1000)] public string? ObservacionesIdentidad { get; set; }
    public List<string> Programas { get; set; } = new();
}
