namespace ISSUNNE.Api.Models;

/// <summary>El valor de una meta en una sede. Qué mide cada código está en <see cref="Planillas.Metas"/>.</summary>
public class MetaUpcm
{
    public short SedeId { get; set; }
    public Sede Sede { get; set; } = null!;
    public string Codigo { get; set; } = string.Empty;
    public decimal Valor { get; set; }
}
