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
    /// <summary>Si tiene familiares que también son afiliados de ISSUNNE. Null: todavía no se preguntó.</summary>
    public bool? PoseeFamiliaresAfiliados { get; set; }
    public ICollection<GastoSaludFamiliar> Gastos { get; set; } = new List<GastoSaludFamiliar>();
    /// <summary>Solo se cargan desde la ficha: la planilla de Salud Familiar no las tiene.</summary>
    public ICollection<AtencionSaludFamiliar> Atenciones { get; set; } = new List<AtencionSaludFamiliar>();
    public ICollection<FamiliarSaludFamiliar> Familiares { get; set; } = new List<FamiliarSaludFamiliar>();
}

/// <summary>Una consulta, o un turno que el paciente canceló. Una por día.</summary>
public class AtencionSaludFamiliar
{
    public long AtencionSFId { get; set; }
    public long RegistroSFId { get; set; }
    public DateTime FechaAtencion { get; set; }
    /// <summary>No cuenta como atención, pero sí en los gráficos. El motivo va en MotivoAusenciaCancelacion.</summary>
    public bool TurnoCancelado { get; set; }
    public string? MotivoConsulta { get; set; }
    public string? MedicoAtendio { get; set; }
    public decimal? PesoKg { get; set; }
    public short? PAS { get; set; }
    public short? PAD { get; set; }
    /// <summary>A quién se lo derivó en la consulta. Los turnos con su asistencia van en <see cref="Derivacion"/>.</summary>
    public string? Derivaciones { get; set; }
    public string? DebeVolver { get; set; }
    /// <summary>Cuándo tiene que volver. No está en la planilla: se carga en la ficha.</summary>
    public DateTime? ProximoTurno { get; set; }
    public string? MotivoAusenciaCancelacion { get; set; }
    public string? Observaciones { get; set; }
}

/// <summary>Un familiar del paciente que también es afiliado de ISSUNNE.</summary>
public class FamiliarSaludFamiliar
{
    public long FamiliarId { get; set; }
    public long RegistroSFId { get; set; }
    public string NombreCompleto { get; set; } = string.Empty;
    /// <summary>Solo los números.</summary>
    public string DNI { get; set; } = string.Empty;
}

/// <summary>Lo que la universidad gastó en un estudio de un paciente, en pesos.</summary>
public class GastoSaludFamiliar : IGasto
{
    public long GastoId { get; set; }
    public long RegistroSFId { get; set; }
    public DateTime? Fecha { get; set; }
    /// <summary>Los de la planilla: LABORATORIO, ELECTROCARDIOGRAMA, MAMOGRAFIA, ECO_DOPPLER, RADIOGRAFIAS u OTROS. Ver <see cref="TipoGasto"/>.</summary>
    public string Categoria { get; set; } = string.Empty;
    public decimal? Importe { get; set; }
    public string? Observaciones { get; set; }
}
