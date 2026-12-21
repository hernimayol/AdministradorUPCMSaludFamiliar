using System.ComponentModel.DataAnnotations;

namespace ISSUNNE.Api.DTOs;

/// <summary>Todo lo que se sabe de un paciente en las sedes del usuario.</summary>
public record FichaResponse(long PacienteId, string? DNI, bool DNIValidado, string Nombre, string? Apellido,
    DateTime? FechaNacimiento, string? Sexo, string? Telefono, string? Email, string? ObservacionesIdentidad,
    IReadOnlyList<ProgramaFichaResponse> Programas);

/// <param name="Valores">Los datos con los que ingresó. Las claves son las de GET /api/planillas/columnas. Solo están los que tienen dato.</param>
/// <param name="VecesAtendido">Incluye las atenciones anteriores que figuran en la planilla y no están cargadas.</param>
/// <param name="AtencionesCargadas">Las que tienen datos en el sistema, sin contar los turnos cancelados.</param>
/// <param name="Metas">Solo en UPCM.</param>
public record ProgramaFichaResponse(long VinculoId, string Codigo, string Nombre, string Sede, string Estado, DateTime? FechaIngreso,
    IReadOnlyDictionary<string, object> Valores, decimal? Imc, int VecesAtendido, int AtencionesCargadas, int TurnosCancelados,
    IReadOnlyList<AtencionResponse> Atenciones, IReadOnlyList<GastoResponse> Gastos, decimal TotalGastos,
    IReadOnlyList<MetaPacienteResponse> Metas);

/// <param name="Orden">1 para la 1ª atención, 2 para la 2ª... Null si el turno se canceló.</param>
public record AtencionResponse(string Id, int? Orden, DateTime? Fecha, bool Cancelada, IReadOnlyDictionary<string, object> Valores, decimal? Imc);

public record GastoResponse(long GastoId, DateTime? Fecha, string Categoria, decimal? Importe, string? Observaciones);

/// <summary>Los datos que cambian. Los que no se envían quedan como están, y los vacíos se borran.</summary>
public class GuardarValoresRequest
{
    [Required] public Dictionary<string, string?> Valores { get; set; } = [];
}

public class GuardarGastoRequest
{
    /// <summary>Solo puede faltar en un gasto importado, porque la planilla no la indica.</summary>
    public DateTime? Fecha { get; set; }
    [Required, StringLength(120)] public string Categoria { get; set; } = string.Empty;
    /// <summary>En pesos. Puede faltar si todavía no se conoce: en ese caso hay que aclararlo en las observaciones.</summary>
    [Range(0, 1_000_000_000)] public decimal? Importe { get; set; }
    [StringLength(500)] public string? Observaciones { get; set; }
}

/// <summary>Cómo mostrar y pedir un dato.</summary>
/// <param name="Grupo">REGISTRO, FACTOR, ASISTENCIA, MEDICION o GASTO.</param>
/// <param name="Tipo">TEXTO, ENTERO, DECIMAL, FECHA, SINO, RESPUESTA, FACTOR o IMPORTE.</param>
/// <param name="Opciones">Respuestas sugeridas.</param>
/// <param name="Codigo">En los gastos, la categoría.</param>
public record ColumnaFichaResponse(string Clave, string Titulo, string Grupo, string Tipo, IReadOnlyList<string> Opciones,
    decimal? Minimo, decimal? Maximo, bool Futura, string? Codigo);

public record ColumnasFichaResponse(IReadOnlyList<ColumnaFichaResponse> RegistroUpcm, IReadOnlyList<ColumnaFichaResponse> AtencionUpcm,
    IReadOnlyList<ColumnaFichaResponse> SaludFamiliar, IReadOnlyList<ColumnaFichaResponse> Gastos);
