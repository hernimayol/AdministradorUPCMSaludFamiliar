using System.ComponentModel.DataAnnotations;

namespace ISSUNNE.Api.DTOs;

/// <param name="Programa">UPCM o SALUD_FAMILIAR.</param>
/// <param name="Clase">ESTUDIO o ATENCION.</param>
/// <param name="Activo">False: ya no se ofrece al cargar gastos, pero los cargados lo siguen mostrando.</param>
public record TipoGastoSedeResponse(string Sede, string Programa, string Codigo, string Nombre, string Clase, bool Activo);

public class CrearTipoGastoRequest
{
    [Required] public string Sede { get; set; } = string.Empty;
    [Required] public string Programa { get; set; } = string.Empty;
    [Required] public string Nombre { get; set; } = string.Empty;
    /// <summary>ESTUDIO o ATENCION.</summary>
    [Required] public string Clase { get; set; } = string.Empty;
}

public class ModificarTipoGastoRequest
{
    [Required] public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
}
