using Microsoft.Data.SqlClient;

namespace ISSUNNE.Api.Monitoreo;

/// <summary>
/// Prepara un error para el registro sin datos de pacientes. Los mensajes de SQL Server pueden traer valores de la fila
/// (un DNI repetido, un texto que no entra en la columna), así que de esos se guarda solo el número de error y dónde
/// pasó.
/// </summary>
public static class Errores
{
    public static Exception ParaRegistrar(Exception e)
    {
        for (var actual = e; actual is not null; actual = actual.InnerException)
            if (actual is SqlException sql)
                return new ErrorSqlOculto(e, sql.Number);
        return e;
    }
}

/// <summary>Un error de SQL Server con el mensaje oculto: conserva el tipo original y la pila.</summary>
public sealed class ErrorSqlOculto(Exception original, int numero) : Exception(
    $"Error {numero} de SQL Server ({original.GetType().Name}). El mensaje no se registra porque puede tener datos de pacientes.")
{
    public int Numero => numero;
    public override string? StackTrace => original.StackTrace;
    public override string ToString() => $"{GetType().FullName}: {Message}{Environment.NewLine}{StackTrace}";
}
