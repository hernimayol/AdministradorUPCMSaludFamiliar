using System.Text.Encodings.Web;
using System.Text.Json;
using ISSUNNE.Api.Models;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;

namespace ISSUNNE.Api.Data;

/// <summary>
/// Arma los registros de auditoría a partir de los cambios que se están por guardar.
/// Incluye todas las tablas, también las que se agreguen más adelante, menos las filas de una importación:
/// son una copia para revisar. Lo que se carga a partir de ellas sí queda registrado.
/// </summary>
public static class Auditor
{
    /// <summary>Datos internos de Identity que no aportan nada a la auditoría.</summary>
    private static readonly HashSet<string> Ignoradas =
        ["SecurityStamp", "ConcurrencyStamp", "AccessFailedCount", "NormalizedUserName", "NormalizedEmail", "NormalizedName"];

    /// <summary>Tabla y columna. Se registra que cambiaron, pero nunca el valor.</summary>
    private static readonly HashSet<string> Secretas = ["Usuarios.PasswordHash", "UsuarioTokens.Value"];

    private const string Oculto = "(oculto)";

    // Deja los acentos legibles. El detalle no se inserta en HTML.
    private static readonly JsonSerializerOptions Json = new() { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Un cambio detectado. El registro se arma después de guardar, cuando ya existe el Id de las altas.</summary>
    public sealed record Cambio(EntityEntry Entrada, string Accion, Dictionary<string, object?>? Detalle);

    /// <summary>Hay que llamarlo antes de guardar: después se pierden los valores anteriores.</summary>
    public static List<Cambio> Detectar(ChangeTracker cambios)
    {
        var resultado = new List<Cambio>();
        foreach (var entrada in cambios.Entries().Where(e => e.Entity is not (RegistroAuditoria or FilaImportacion or Notificacion or NotificacionLeida or Mensaje or MensajeLeido)))
        {
            switch (entrada.State)
            {
                case EntityState.Added:
                    resultado.Add(new Cambio(entrada, "ALTA", null));
                    break;
                case EntityState.Deleted:
                    resultado.Add(new Cambio(entrada, "BAJA", Valores(entrada)));
                    break;
                case EntityState.Modified:
                    // Identity marca todas las columnas como modificadas: hay que comparar los valores.
                    var modificadas = Auditables(entrada)
                        .Where(p => !p.Metadata.GetValueComparer().Equals(p.OriginalValue, p.CurrentValue))
                        .ToDictionary(Columna, p => (object?)new
                        {
                            antes = Mostrar(p, p.OriginalValue),
                            despues = Mostrar(p, p.CurrentValue)
                        });
                    if (modificadas.Count > 0)
                        resultado.Add(new Cambio(entrada, "MODIFICACION", modificadas));
                    break;
            }
        }
        return resultado;
    }

    /// <summary>Hay que llamarlo después de guardar.</summary>
    public static RegistroAuditoria Registrar(Cambio cambio, long? usuarioId, short? sedeId, long? pacienteId) => new()
    {
        SedeId = sedeId,
        PacienteId = pacienteId,
        UsuarioId = usuarioId,
        Entidad = cambio.Entrada.Metadata.GetTableName()!,
        EntidadId = string.Join('-', cambio.Entrada.Metadata.FindPrimaryKey()!.Properties
            .Select(p => cambio.Entrada.Property(p).CurrentValue)),
        Accion = cambio.Accion,
        Fecha = DateTime.UtcNow,
        Detalle = JsonSerializer.Serialize(cambio.Detalle ?? Valores(cambio.Entrada), Json)
    };

    public static RegistroAuditoria Consulta(
        string accion, string entidad, string entidadId, object? detalle, long? usuarioId, short? sedeId) => new()
    {
        SedeId = sedeId,
        PacienteId = entidad == "Pacientes" && long.TryParse(entidadId, out var id) ? id : null,
        UsuarioId = usuarioId,
        Entidad = entidad,
        EntidadId = entidadId,
        Accion = accion,
        Fecha = DateTime.UtcNow,
        Detalle = detalle is null ? null : JsonSerializer.Serialize(detalle, Json)
    };

    private static Dictionary<string, object?> Valores(EntityEntry entrada) =>
        Auditables(entrada).Where(p => p.CurrentValue is not null).ToDictionary(Columna, p => Mostrar(p, p.CurrentValue));

    private static IEnumerable<PropertyEntry> Auditables(EntityEntry entrada) =>
        entrada.Properties.Where(p => !Ignoradas.Contains(Columna(p)));

    private static object? Mostrar(PropertyEntry p, object? valor) =>
        valor is not null && Secretas.Contains($"{p.EntityEntry.Metadata.GetTableName()}.{Columna(p)}") ? Oculto : valor;

    private static string Columna(PropertyEntry p) => p.Metadata.GetColumnName();
}
