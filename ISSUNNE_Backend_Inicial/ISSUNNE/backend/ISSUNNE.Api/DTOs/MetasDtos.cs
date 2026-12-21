using System.ComponentModel.DataAnnotations;

namespace ISSUNNE.Api.DTOs;

public record MetasDeSedeResponse(string Sede, IReadOnlyList<MetaResponse> Metas);

/// <summary>Una meta con los valores que se pueden cambiar.</summary>
/// <param name="EsMinimo">True: hay que llegar al valor ("al menos"). False: hay que estar por debajo ("menor a").</param>
public record MetaResponse(string Codigo, string Nombre, string Unidad, bool EsMinimo, string Objetivo, IReadOnlyList<LimiteResponse> Limites);

/// <param name="Entero">No admite decimales.</param>
public record LimiteResponse(string Codigo, string Titulo, decimal Valor, decimal Minimo, decimal Maximo, bool Entero);

/// <summary>Los valores que cambian, por código. Los que no se envían quedan como están.</summary>
public class GuardarMetasRequest
{
    [Required] public Dictionary<string, decimal?> Valores { get; set; } = [];
}

/// <summary>Cómo está un paciente respecto de una meta, según su última medición.</summary>
/// <param name="Medido">"128/85 mmHg". Null si nunca se midió.</param>
/// <param name="AlIngreso">True: todavía no se midió en ningún control y se usó el dato con el que ingresó.</param>
/// <param name="Cumple">Null si nunca se midió.</param>
public record MetaPacienteResponse(string Codigo, string Nombre, string Objetivo, string? Medido, DateTime? Fecha, bool AlIngreso, bool? Cumple);
