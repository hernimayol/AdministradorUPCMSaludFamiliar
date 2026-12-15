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
    [MinLength(1, ErrorMessage = "Indicá al menos un programa (SALUD_FAMILIAR y/o UPCM).")]
    public List<string> Programas { get; set; } = new();
    /// <summary>CORRIENTES o CHACO. Se puede omitir si el usuario tiene acceso a una sola sede.</summary>
    [StringLength(20)] public string? Sede { get; set; }
    /// <summary>
    /// Si el DNI validado ya está registrado, agrega a esa persona los programas en la sede indicada,
    /// sin cambiar sus datos. Sin esto, la API responde 409 para que el usuario lo confirme.
    /// </summary>
    public bool VincularExistente { get; set; }
    /// <summary>Fecha de ingreso a los programas. Si no se envía, se usa la fecha del día.</summary>
    public DateTime? FechaIngreso { get; set; }
}
