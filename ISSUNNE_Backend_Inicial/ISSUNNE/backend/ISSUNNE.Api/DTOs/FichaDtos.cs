using System.ComponentModel.DataAnnotations;

namespace ISSUNNE.Api.DTOs;

/// <summary>Todo lo que se sabe de un paciente en las sedes del usuario.</summary>
public record FichaResponse(long PacienteId, string? DNI, bool DNIValidado, string Nombre, string? Apellido,
    DateTime? FechaNacimiento, string? Sexo, string? Telefono, string? Email, string? ObservacionesIdentidad,
    IReadOnlyList<ProgramaFichaResponse> Programas);

/// <param name="Valores">Los datos con los que ingresó. Las claves son las de GET /api/planillas/columnas. Solo están los que tienen dato.</param>
/// <param name="VecesAtendido">En UPCM, incluye las atenciones anteriores que figuran en la planilla y no están cargadas.</param>
/// <param name="AtencionesCargadas">Las que tienen datos en el sistema, sin contar los turnos cancelados.</param>
/// <param name="Metas">Solo en UPCM.</param>
/// <param name="Baja">Null si está activo.</param>
/// <param name="Familiares">Solo en Salud Familiar.</param>
/// <param name="HbA1c">Solo en UPCM: la meta de HbA1c del paciente y cuándo toca repetirla.</param>
public record ProgramaFichaResponse(long VinculoId, string Codigo, string Nombre, string Sede, string Estado, DateTime? FechaIngreso,
    IReadOnlyDictionary<string, object> Valores, decimal? Imc, int VecesAtendido, int AtencionesCargadas, int TurnosCancelados,
    IReadOnlyList<AtencionResponse> Atenciones, IReadOnlyList<GastoResponse> Gastos, decimal TotalGastos,
    IReadOnlyList<MetaPacienteResponse> Metas, IReadOnlyList<DerivacionResponse> Derivaciones, BajaResponse? Baja,
    IReadOnlyList<TipoGastoResponse> TiposDeGasto, FamiliaresResponse? Familiares, ControlHbA1cResponse? HbA1c);

/// <param name="Posee">Si tiene familiares que también son afiliados de ISSUNNE. Null: todavía no se preguntó.</param>
public record FamiliaresResponse(bool? Posee, IReadOnlyList<FamiliarResponse> Lista);

public record FamiliarResponse(long FamiliarId, string NombreCompleto, string DNI);

/// <summary>Reemplaza la respuesta y la lista entera.</summary>
public class GuardarFamiliaresRequest
{
    /// <summary>Con true hay que indicar al menos un familiar; con false o null, ninguno.</summary>
    public bool? Posee { get; set; }
    [MaxLength(30)] public List<FamiliarRequest> Lista { get; set; } = [];
}

public class FamiliarRequest
{
    [StringLength(200)] public string? NombreCompleto { get; set; }
    [StringLength(20)] public string? DNI { get; set; }
}

/// <summary>Un estudio o una atención que se puede elegir al cargar un gasto. Los que ya no se usan aparecen solo si algún gasto los tiene.</summary>
/// <param name="Clase">ESTUDIO o ATENCION.</param>
public record TipoGastoResponse(string Codigo, string Nombre, string Clase, bool Activo);

public record BajaResponse(DateTime? Fecha, string? Motivo);

public class GuardarBajaRequest
{
    public DateTime? Fecha { get; set; }
    [StringLength(500)] public string? Motivo { get; set; }
}

/// <param name="Id">"A" o "S" y un número en UPCM; "F" y un número en Salud Familiar.</param>
/// <param name="Orden">1 para la 1ª atención, 2 para la 2ª... Null si el turno se canceló.</param>
public record AtencionResponse(string Id, int? Orden, DateTime? Fecha, bool Cancelada, IReadOnlyDictionary<string, object> Valores, decimal? Imc);

/// <param name="Nombre">El del tipo de gasto: "Laboratorio", "Cardiología"...</param>
/// <param name="Clase">ESTUDIO o ATENCION.</param>
public record GastoResponse(long GastoId, DateTime? Fecha, string Categoria, decimal? Importe, string? Observaciones, string Nombre, string Clase);

/// <param name="Asistio">Null: todavía no se sabe.</param>
public record DerivacionResponse(long DerivacionId, string Profesion, DateTime FechaTurno, bool? Asistio);

public class GuardarDerivacionRequest
{
    /// <summary>A quién se deriva: una profesión o un programa.</summary>
    [StringLength(100)] public string? Profesion { get; set; }
    /// <summary>Puede ser posterior a hoy.</summary>
    public DateTime? FechaTurno { get; set; }
    /// <summary>Null mientras no se sepa. No se puede indicar antes del día del turno.</summary>
    public bool? Asistio { get; set; }
}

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
    IReadOnlyList<ColumnaFichaResponse> SaludFamiliar, IReadOnlyList<ColumnaFichaResponse> Gastos,
    IReadOnlyList<ColumnaFichaResponse> AtencionSaludFamiliar);
