using ISSUNNE.Api.Planillas;

namespace ISSUNNE.Api.DTOs;

public record ImportacionResumen(long ImportacionId, string NombreArchivo, string Sede, DateTime Fecha, string Estado,
    int TotalFilas, int FilasAceptadas, int FilasObservadas);

public record ColumnaResponse(string Clave, string Titulo, string Tipo, IReadOnlyList<string> Opciones);

/// <param name="Columnas">Las que tienen datos en esta hoja, en orden, para armar la tabla de revisión.</param>
/// <param name="ColumnasIgnoradas">Encabezados del archivo que el sistema no conoce: sus datos no se cargan.</param>
public record HojaResponse(string Nombre, string Tipo, int Filas, IReadOnlyList<ColumnaResponse> Columnas,
    IReadOnlyList<string> ColumnasIgnoradas);

/// <param name="Estado">ACEPTADA, OBSERVADA (tiene errores) o RECHAZADA (el usuario la excluyó).</param>
/// <param name="Accion">ALTA, VINCULO, ACTUALIZACION o SIN_CAMBIOS. Null si la fila no se carga.</param>
/// <param name="Valores">Lo que se va a cargar: el archivo con las correcciones.</param>
public record FilaResponse(long FilaId, string Hoja, int Numero, string Estado, string? Accion,
    IReadOnlyDictionary<string, string> Valores, IReadOnlyCollection<string> Corregidas, IReadOnlyList<Mensaje> Mensajes, long? PacienteId);

public record ImportacionResponse(ImportacionResumen Resumen, IReadOnlyList<HojaResponse> Hojas,
    IReadOnlyList<HojaIgnorada> HojasIgnoradas, IReadOnlyList<FilaResponse> Filas);

public class CorregirFilaRequest
{
    /// <summary>Solo las columnas que cambian. Un texto vacío borra el dato.</summary>
    public Dictionary<string, string?> Valores { get; set; } = [];
    /// <summary>True: la fila no se carga.</summary>
    public bool Excluida { get; set; }
}
