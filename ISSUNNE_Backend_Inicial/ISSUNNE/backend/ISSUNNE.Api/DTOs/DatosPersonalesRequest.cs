using System.ComponentModel.DataAnnotations;

namespace ISSUNNE.Api.DTOs;

/// <summary>Los datos de la persona, sin importar en qué programa o sede se atiende.</summary>
public class DatosPersonalesRequest : IValidatableObject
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

    public IEnumerable<ValidationResult> Validate(ValidationContext validationContext)
    {
        if (Nombre.Trim().Length < 2)
            yield return new ValidationResult("El nombre tiene que tener al menos 2 letras.", [nameof(Nombre)]);
        if (FechaNacimiento is { } fecha && (fecha.Date > DateTime.Today || fecha.Year < 1900))
            yield return new ValidationResult("La fecha de nacimiento no es válida o es posterior a hoy.", [nameof(FechaNacimiento)]);
    }
}
