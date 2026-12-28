using System.Security.Cryptography;
using System.Text;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Options;

namespace ISSUNNE.Api.Data;

/// <summary>
/// Los avisos de la campana sobre los pacientes, las importaciones y las cuentas. Los de cada sede los ven esa sede y
/// el administrador general; los de las cuentas, solo el administrador general.
/// </summary>
public class Avisos(IssunneDbContext db, IOptions<IdentityOptions> identidad)
{
    /// <summary>Se avisa de un turno el día anterior. Si ese día no se pudo, el mismo día del turno.</summary>
    public const int DiasDeAnticipacion = 1;
    /// <summary>Los avisos de turnos se borran después de este tiempo: el turno ya pasó.</summary>
    public const int DiasQueQuedanLosTurnos = 30;
    /// <summary>Cuántos pacientes se nombran en un aviso con varios; el resto está en la pantalla.</summary>
    public const int NombresEnUnAviso = 10;

    /// <summary>
    /// Lo que se revisa una vez por día, en cada sede: los turnos de mañana y de hoy (uno por turno, una sola vez), los
    /// pacientes de UPCM sin el próximo control cargado, y las HbA1c vencidas. Estos dos últimos son un aviso por sede
    /// que se reemplaza cuando cambia la lista y se borra cuando queda vacía.
    /// </summary>
    public async Task RevisarAsync(CancellationToken cancellationToken)
    {
        var hoy = DateTime.Today;
        var ahora = DateTime.UtcNow;
        var sedes = await db.Sedes.AsNoTracking().Where(s => s.Activo).ToDictionaryAsync(s => s.Codigo, s => s.SedeId, cancellationToken);
        var codigos = sedes.Keys.ToList();

        await db.Notificaciones.Where(n => n.Tipo == TiposNotificacion.TurnoProximo && n.Fecha < ahora.AddDays(-DiasQueQuedanLosTurnos))
            .ExecuteDeleteAsync(cancellationToken);
        var turnos = await Turnos.ProximosAsync(db, codigos, hoy, hoy.AddDays(DiasDeAnticipacion), cancellationToken);
        var claves = turnos.Select(ClaveDe).ToList();
        var avisados = (await db.Notificaciones.Where(n => n.Tipo == TiposNotificacion.TurnoProximo && claves.Contains(n.Clave!))
            .Select(n => n.Clave!).ToListAsync(cancellationToken)).ToHashSet();
        foreach (var turno in turnos.Where(t => !avisados.Contains(ClaveDe(t))))
            db.Notificaciones.Add(new Notificacion
            {
                Fecha = ahora, Tipo = TiposNotificacion.TurnoProximo, Clave = ClaveDe(turno), SedeId = sedes[turno.Sede],
                Enlace = Ficha(turno.Programa, turno.PacienteId),
                Titulo = turno.Fecha == hoy ? "Hay un turno hoy" : "Se acerca un turno",
                Mensaje = MensajeDe(turno, hoy)
            });
        await db.SaveChangesAsync(cancellationToken);

        var sinProximo = await Turnos.SinProximoControlAsync(db, codigos, cancellationToken);
        var hba1c = (await PendientesHbA1c.ListarAsync(db, codigos, hoy, cancellationToken))
            .Where(p => p.Control.Estado == ControlHbA1c.Vencida).ToList();
        foreach (var (codigo, sedeId) in sedes)
        {
            var faltan = sinProximo.Where(p => p.Sede == codigo).ToList();
            await PorSedeAsync(TiposNotificacion.SinProximoControl, sedeId, codigo, faltan.Select(p => p.PacienteId),
                "Falta cargar el próximo control",
                $"{Pacientes(faltan.Count)} de UPCM con 2 atenciones o más no {(faltan.Count == 1 ? "tiene" : "tienen")} "
                    + $"cargado el próximo control: {Nombres(faltan.Select(p => NombreDe(p.Nombre, p.Apellido)))}.",
                "/turnos", cancellationToken);
            var vencidas = hba1c.Where(p => p.Sede == codigo).ToList();
            await PorSedeAsync(TiposNotificacion.HbA1cVencidas, sedeId, codigo, vencidas.Select(p => p.PacienteId),
                "Hay HbA1c vencidas",
                $"{Pacientes(vencidas.Count)} de UPCM {(vencidas.Count == 1 ? "tiene" : "tienen")} la HbA1c vencida: "
                    + $"{Nombres(vencidas.Select(p => NombreDe(p.Nombre, p.Apellido)))}.",
                "/hba1c", cancellationToken);
        }
    }

    /// <summary>
    /// Mientras una importación sin confirmar tenga filas observadas, hay un aviso para su sede. Se actualiza al
    /// corregirlas y se borra al confirmarla, al cancelarla o cuando ya no quedan observadas.
    /// </summary>
    public async Task ImportacionAsync(Importacion importacion, CancellationToken cancellationToken)
    {
        var clave = $"I{importacion.ImportacionId}";
        var avisos = db.Notificaciones.Where(n => n.Tipo == TiposNotificacion.ImportacionConErrores && n.Clave == clave);
        if (importacion.Estado != Importacion.Pendiente || importacion.FilasObservadas is not > 0)
        {
            await avisos.ExecuteDeleteAsync(cancellationToken);
            return;
        }
        var observadas = importacion.FilasObservadas.Value;
        var mensaje = $"El archivo {importacion.NombreArchivo} tiene {(observadas == 1 ? "1 fila" : $"{observadas} filas")} con errores. "
            + "Hay que corregirlas o dejarlas afuera antes de confirmar la importación: hasta entonces no se carga ningún paciente.";
        if (await avisos.FirstOrDefaultAsync(cancellationToken) is { } aviso)
            aviso.Mensaje = mensaje;
        else
            db.Notificaciones.Add(new Notificacion
            {
                Fecha = DateTime.UtcNow, Tipo = TiposNotificacion.ImportacionConErrores, Clave = clave, SedeId = importacion.SedeId,
                Enlace = $"/planillas/{importacion.ImportacionId}", Titulo = "Importación con errores", Mensaje = mensaje
            });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>Una cuenta se acaba de bloquear por contraseñas incorrectas. Lo ve solo el administrador general.</summary>
    public async Task CuentaBloqueadaAsync(Usuario usuario, CancellationToken cancellationToken)
    {
        var bloqueo = identidad.Value.Lockout;
        db.Notificaciones.Add(new Notificacion
        {
            Fecha = DateTime.UtcNow, Tipo = TiposNotificacion.CuentaBloqueada, Enlace = "/usuarios",
            Titulo = "Se bloqueó una cuenta",
            Mensaje = $"La cuenta de {usuario.Nombre} ({usuario.Email}) se bloqueó {bloqueo.DefaultLockoutTimeSpan.TotalMinutes:0} minutos "
                + $"por {bloqueo.MaxFailedAccessAttempts} contraseñas incorrectas seguidas. Si no fue esa persona, alguien "
                + "puede estar intentando entrar con su usuario."
        });
        await db.SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// Un aviso por sede que resume una lista de pacientes. Si la lista es la misma, queda el que está (leído o no);
    /// si cambió, se reemplaza por uno nuevo sin leer; si está vacía, se borra.
    /// </summary>
    private async Task PorSedeAsync(string tipo, short sedeId, string sede, IEnumerable<long> pacientes, string titulo,
        string mensaje, string enlace, CancellationToken cancellationToken)
    {
        var ids = pacientes.Order().ToList();
        var anteriores = db.Notificaciones.Where(n => n.Tipo == tipo && n.SedeId == sedeId);
        if (ids.Count == 0)
        {
            await anteriores.ExecuteDeleteAsync(cancellationToken);
            return;
        }
        // La clave cambia si cambia la lista: así se sabe si hay que avisar de nuevo.
        var huella = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(string.Join(',', ids))))[..16];
        var clave = $"{sede}:{ids.Count}:{huella}";
        if (await anteriores.AnyAsync(n => n.Clave == clave, cancellationToken))
            return;
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        await anteriores.ExecuteDeleteAsync(cancellationToken);
        db.Notificaciones.Add(new Notificacion
        {
            Fecha = DateTime.UtcNow, Tipo = tipo, Clave = clave, SedeId = sedeId, Enlace = enlace, Titulo = titulo, Mensaje = mensaje
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }

    /// <summary>Distinta para cada turno y cada fecha: si el turno se cambia de día, se avisa de nuevo.</summary>
    private static string ClaveDe(TurnoResponse turno) => $"{turno.Id}:{turno.Fecha:yyyyMMdd}";

    private static string MensajeDe(TurnoResponse turno, DateTime hoy)
    {
        var nombre = NombreDe(turno.Nombre, turno.Apellido);
        var cuando = $"el {turno.Fecha:dd'/'MM'/'yyyy} ({(turno.Fecha == hoy ? "hoy" : "mañana")})";
        return turno.Tipo switch
        {
            Turnos.Derivacion => $"Se acerca el turno de {nombre} con {turno.Profesion} para {cuando}.",
            Turnos.ControlUpcm => $"Se acerca el próximo control de UPCM de {nombre} para {cuando}.",
            _ => $"Se acerca el próximo turno de Salud Familiar de {nombre} para {cuando}."
        };
    }

    private static string Ficha(string programa, long pacienteId) =>
        $"/pacientes/{(programa == Catalogo.HojaSaludFamiliar.Programa ? "salud-familiar" : "upcm")}/{pacienteId}";

    private static string NombreDe(string nombre, string? apellido) => apellido is null ? nombre : $"{apellido}, {nombre}";

    private static string Pacientes(int cantidad) => cantidad == 1 ? "1 paciente" : $"{cantidad} pacientes";

    /// <summary>"Pérez, Ana; Gómez, Luis y 3 más".</summary>
    private static string Nombres(IEnumerable<string> nombres)
    {
        var lista = nombres.ToList();
        var primeros = string.Join("; ", lista.Take(NombresEnUnAviso));
        return lista.Count > NombresEnUnAviso ? $"{primeros} y {lista.Count - NombresEnUnAviso} más" : primeros;
    }
}
