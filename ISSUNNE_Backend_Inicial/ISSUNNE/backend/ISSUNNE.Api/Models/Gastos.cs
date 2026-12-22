namespace ISSUNNE.Api.Models;

/// <summary>Un gasto de un paciente en un programa: un estudio o una atención con un profesional.</summary>
public interface IGasto
{
    long GastoId { get; set; }
    /// <summary>La planilla no la indica: en los gastos importados queda vacía.</summary>
    DateTime? Fecha { get; set; }
    /// <summary>El código de un <see cref="TipoGasto"/> de la sede y el programa.</summary>
    string Categoria { get; set; }
    /// <summary>Null si todavía no se conoce: el texto que tenía la celda queda en Observaciones.</summary>
    decimal? Importe { get; set; }
    string? Observaciones { get; set; }
}

/// <summary>
/// Un estudio o una atención con un profesional que se paga, en una sede y un programa. Los administradores agregan
/// tipos o dejan de usarlos, pero no se borran: los gastos cargados los siguen usando.
/// </summary>
public class TipoGasto
{
    public const string Estudio = "ESTUDIO";
    public const string Atencion = "ATENCION";

    public int TipoGastoId { get; set; }
    public short SedeId { get; set; }
    public Sede Sede { get; set; } = null!;
    public short ProgramaId { get; set; }
    public Programa Programa { get; set; } = null!;
    /// <summary>Lo que guarda cada gasto. Los de los estudios de Salud Familiar son los de la planilla.</summary>
    public string Codigo { get; set; } = string.Empty;
    public string Nombre { get; set; } = string.Empty;
    /// <summary><see cref="Estudio"/> o <see cref="Atencion"/>.</summary>
    public string Clase { get; set; } = Estudio;
    /// <summary>False: no se ofrece para cargar gastos nuevos.</summary>
    public bool Activo { get; set; } = true;
    public int Orden { get; set; }
}
