namespace ISSUNNE.Api.Models;

/// <summary>Datos de un paciente en Salud Familiar. Uno por vínculo con el programa.</summary>
public class RegistroSaludFamiliar
{
    public long RegistroSFId { get; set; }
    public long PacienteProgramaId { get; set; }
    /// <summary>El ID que el paciente tiene en la planilla de la sede.</summary>
    public string? NumeroPacienteOrigen { get; set; }
    public DateTime? FechaRegistro { get; set; }
    public DateTime? FechaAsignacionEquipo { get; set; }
    public short? EdadAlRegistro { get; set; }
    public string? TipoCircuito { get; set; }
    public string? MedicoReferente { get; set; }
    public string? LocalidadSector { get; set; }
    public string? MotivoIncorporacion { get; set; }
    public string? AntecedentesFactoresRiesgo { get; set; }
    public bool? EnfermedadCronica { get; set; }
    public bool? CoordinacionInterdisciplinaria { get; set; }
    public DateTime? FechaConsultaInicial { get; set; }
    public string? GrupoRiesgoInicial { get; set; }
    public bool? HistoriaClinicaDocumentada { get; set; }
    public bool? VacunacionTamizajesAlDia { get; set; }
    public bool? EvaluacionFamiliarSocial { get; set; }
    public DateTime? FechaPlanCuidados { get; set; }
    public bool? PlanCuidadosRegistrado { get; set; }
    public string? DerivacionesTexto { get; set; }
    public string? Observaciones { get; set; }
    public string? GrupoFamiliar { get; set; }
    public ICollection<GastoSaludFamiliar> Gastos { get; set; } = new List<GastoSaludFamiliar>();
}

/// <summary>Lo que la universidad gastó en un estudio de un paciente, en pesos.</summary>
public class GastoSaludFamiliar
{
    public long GastoId { get; set; }
    public long RegistroSFId { get; set; }
    /// <summary>La planilla no la indica: en los gastos importados queda vacía.</summary>
    public DateTime? Fecha { get; set; }
    /// <summary>LABORATORIO, ELECTROCARDIOGRAMA, MAMOGRAFIA, ECO_DOPPLER, RADIOGRAFIAS u OTROS.</summary>
    public string Categoria { get; set; } = string.Empty;
    /// <summary>Null si todavía no se conoce: el texto que tenía la celda queda en Observaciones.</summary>
    public decimal? Importe { get; set; }
    public string? Observaciones { get; set; }
}
