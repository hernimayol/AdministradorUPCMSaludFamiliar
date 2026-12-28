namespace ISSUNNE.Api.Models;

/// <summary>Datos con los que un paciente ingresó a UPCM. Uno por vínculo con el programa.</summary>
public class RegistroUpcm
{
    public long RegistroUPCMId { get; set; }
    public long PacienteProgramaId { get; set; }
    /// <summary>El ID que el paciente tiene en las planillas de la sede.</summary>
    public string? IdPacienteOrigen { get; set; }
    public DateTime? FechaIngreso { get; set; }
    public short? EdadAlIngreso { get; set; }
    public string? ObraSocialSector { get; set; }
    public string? MotivoIngreso { get; set; }
    public string? DiagnosticosCVMetabolicos { get; set; }
    public string? RiesgoCVInicial { get; set; }
    public decimal? PesoInicialKg { get; set; }
    public decimal? TallaInicialM { get; set; }
    public decimal? CinturaInicialCm { get; set; }
    public short? PASInicial { get; set; }
    public short? PADInicial { get; set; }
    public decimal? HbA1cInicial { get; set; }
    public decimal? LDLInicial { get; set; }
    public decimal? TrigliceridosIniciales { get; set; }
    /// <summary>Meta de HbA1c propia del paciente, que reemplaza la de la sede. Null: vale la de la sede.</summary>
    public decimal? MetaHbA1c { get; set; }
    /// <summary>Por qué tiene meta propia (edad, otras enfermedades, riesgo de hipoglucemia). Obligatorio si hay meta.</summary>
    public string? MotivoMetaHbA1c { get; set; }
    public string? Observaciones { get; set; }
    public ICollection<FactorRiesgoUpcm> Factores { get; set; } = new List<FactorRiesgoUpcm>();
    public ICollection<AtencionUpcm> Atenciones { get; set; } = new List<AtencionUpcm>();
    public ICollection<SeguimientoUpcm> Seguimientos { get; set; } = new List<SeguimientoUpcm>();
    /// <summary>Solo se cargan desde la ficha: la planilla de UPCM no los tiene.</summary>
    public ICollection<GastoUpcm> Gastos { get; set; } = new List<GastoUpcm>();
}

public class GastoUpcm : IGasto
{
    public long GastoId { get; set; }
    public long RegistroUPCMId { get; set; }
    public DateTime? Fecha { get; set; }
    public string Categoria { get; set; } = string.Empty;
    public decimal? Importe { get; set; }
    public string? Observaciones { get; set; }
}

public class FactorRiesgoUpcm
{
    public const string Otros = "OTROS";

    public long FactorRiesgoId { get; set; }
    public long RegistroUPCMId { get; set; }
    /// <summary>HTA, DM2, DISLIPEMIA, OBESIDAD, TABAQUISMO, ERC, ECV_PREVIA u OTROS (texto libre en Detalle).</summary>
    public string CodigoFactor { get; set; } = string.Empty;
    public bool? Presente { get; set; }
    public string? Detalle { get; set; }
}

/// <summary>Una visita: circuito, derivaciones y estudios. Las mediciones van en <see cref="SeguimientoUpcm"/>.</summary>
public class AtencionUpcm
{
    public long AtencionUPCMId { get; set; }
    public long RegistroUPCMId { get; set; }
    public short? NumeroAtencion { get; set; }
    public short? CantidadAtencionesAcumuladas { get; set; }
    public DateTime? FechaAtencion { get; set; }
    /// <summary>El paciente no vino. No cuenta como atención, pero sí para los indicadores. El motivo va en MotivoAusenciaCancelacion.</summary>
    public bool TurnoCancelado { get; set; }
    public string? CircuitoCompleto { get; set; }
    public string? DerivacionesOtorgadas { get; set; }
    public string? RealizoCircuitoMismoDia { get; set; }
    public string? AsistioNutricion { get; set; }
    public string? AsistioPsicologia { get; set; }
    public string? EstudiosSolicitados { get; set; }
    public string? DebeVolver { get; set; }
    public string? DebeColocarseMapa24hs { get; set; }
    public string? EstudiosRealizados { get; set; }
    public string? VolvioDespuesEstudios { get; set; }
    public string? MotivoAusenciaCancelacion { get; set; }
    public string? CalculoRiesgoRealizado { get; set; }
    public string? Observaciones { get; set; }
    public string? FuenteHoja { get; set; }
    public int? FilaOrigen { get; set; }
}

/// <summary>Las mediciones de un control.</summary>
public class SeguimientoUpcm
{
    public long SeguimientoUPCMId { get; set; }
    public long RegistroUPCMId { get; set; }
    public short? NumeroControl { get; set; }
    public DateTime? FechaControl { get; set; }
    public decimal? PesoKg { get; set; }
    public decimal? CinturaCm { get; set; }
    public short? PAS { get; set; }
    public short? PAD { get; set; }
    public decimal? HbA1c { get; set; }
    public decimal? LDL { get; set; }
    public decimal? Trigliceridos { get; set; }
    public short? ActividadFisicaMinSemana { get; set; }
    public decimal? AdherenciaPorcentaje { get; set; }
    public string? TabaquismoActual { get; set; }
    public string? Hipoglucemias { get; set; }
    public string? EventosCVInternaciones { get; set; }
    public string? Derivaciones { get; set; }
    public string? EducacionRecibida { get; set; }
    public string? ConductaAjustes { get; set; }
    public DateTime? ProximoControl { get; set; }
    /// <summary>Lo calcula el sistema a partir de las metas: no se importa.</summary>
    public string? EstadoGlobal { get; set; }
    public string? Observaciones { get; set; }
    public string? FuenteHoja { get; set; }
    public int? FilaOrigen { get; set; }
}
