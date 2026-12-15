namespace ISSUNNE.Api.Models;

/// <summary>Un archivo subido. Sus filas se revisan antes de confirmar; hasta entonces no se carga ningún paciente.</summary>
public class Importacion
{
    public const string Pendiente = "PENDIENTE";
    public const string Confirmada = "CONFIRMADA";
    public const string Cancelada = "CANCELADA";

    public long ImportacionId { get; set; }
    public string NombreArchivo { get; set; } = string.Empty;
    public short SedeId { get; set; }
    public Sede Sede { get; set; } = null!;
    public DateTime FechaImportacion { get; set; }
    public string Estado { get; set; } = Pendiente;
    public int? TotalFilas { get; set; }
    public int? FilasAceptadas { get; set; }
    public int? FilasObservadas { get; set; }
    public long? UsuarioId { get; set; }
    /// <summary>JSON con las hojas leídas y las que se ignoraron.</summary>
    public string? Observaciones { get; set; }
    public ICollection<FilaImportacion> Filas { get; set; } = new List<FilaImportacion>();
}

public class FilaImportacion
{
    public const string Aceptada = "ACEPTADA";
    /// <summary>Tiene un error: no se carga hasta que se corrija.</summary>
    public const string Observada = "OBSERVADA";
    /// <summary>El usuario decidió no cargarla.</summary>
    public const string Excluida = "RECHAZADA";

    public long FilaImportacionId { get; set; }
    public long ImportacionId { get; set; }
    public string Hoja { get; set; } = string.Empty;
    public string TipoHoja { get; set; } = string.Empty;
    public int NumeroFilaOrigen { get; set; }
    public string? DNIOrigen { get; set; }
    public string? IdentificadorOrigen { get; set; }
    /// <summary>JSON {columna: texto} tal como vino en el archivo. No se modifica.</summary>
    public string DatosOriginales { get; set; } = "{}";
    /// <summary>JSON {columna: texto} con lo que el usuario corrigió. Reemplaza a lo original.</summary>
    public string? Correcciones { get; set; }
    public string EstadoValidacion { get; set; } = Aceptada;
    /// <summary>JSON con la acción (alta o actualización), los errores y los avisos.</summary>
    public string? MensajeValidacion { get; set; }
    public long? PacienteId { get; set; }
    public Paciente? Paciente { get; set; }
}
