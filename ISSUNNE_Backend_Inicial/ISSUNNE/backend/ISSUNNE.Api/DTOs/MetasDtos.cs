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
/// <param name="Propia">True: el objetivo es la meta propia del paciente y no la de la sede (solo en la HbA1c).</param>
public record MetaPacienteResponse(string Codigo, string Nombre, string Objetivo, string? Medido, DateTime? Fecha, bool AlIngreso, bool? Cumple,
    bool Propia = false);

/// <summary>
/// La HbA1c de un paciente de UPCM: contra qué meta se compara y cuándo toca repetirla. Según la guía de la ADA, cada
/// 3 meses si no está en meta y cada 6 si está en meta.
/// </summary>
/// <param name="Meta">La que vale para el paciente: la propia o, si no tiene, la de la sede.</param>
/// <param name="MetaSede">La de la sede, para mostrarla junto a la propia.</param>
/// <param name="Propia">True si tiene meta propia.</param>
/// <param name="Motivo">Por qué tiene meta propia. Null si no tiene.</param>
/// <param name="Ultima">La última HbA1c, de un control o la del ingreso. Null si nunca se midió.</param>
/// <param name="Fecha">De la última. Null si nunca se midió o si se cargó sin fecha.</param>
/// <param name="AlIngreso">True si la última es la del ingreso.</param>
/// <param name="EnMeta">Null si nunca se midió.</param>
/// <param name="CadaMeses">3 o 6. Null si nunca se midió.</param>
/// <param name="Proxima">Cuándo hay que repetirla. Null si no se sabe (sin fecha) o si está de baja.</param>
/// <param name="Estado">
/// AL_DIA; PROXIMA: vence en los próximos 30 días; VENCIDA; SIN_DATO: tiene DM2 y nunca se midió, o la última no
/// tiene fecha; NO_CORRESPONDE: está de baja, no tiene DM2, o no se respondió si tiene DM2 y nunca se midió.
/// </param>
public record ControlHbA1cResponse(decimal Meta, decimal MetaSede, bool Propia, string? Motivo, decimal? Ultima, DateTime? Fecha,
    bool AlIngreso, bool? EnMeta, int? CadaMeses, DateTime? Proxima, string Estado);

/// <summary>Meta de HbA1c propia del paciente. Con Valor null se borra y vuelve a valer la de la sede.</summary>
public class GuardarMetaHbA1cRequest
{
    public decimal? Valor { get; set; }
    [StringLength(300)] public string? Motivo { get; set; }
}

/// <summary>Un paciente de UPCM al que le toca repetir la HbA1c, o que nunca se la hizo.</summary>
/// <param name="VinculoId">El de UPCM en esa sede, para abrir la ficha en ese programa.</param>
public record HbA1cPendienteResponse(long PacienteId, long VinculoId, string Nombre, string? Apellido, string? DNI, string Sede,
    ControlHbA1cResponse Control);
