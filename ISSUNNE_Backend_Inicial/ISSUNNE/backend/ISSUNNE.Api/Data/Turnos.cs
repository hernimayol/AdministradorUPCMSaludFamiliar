using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Data;

/// <summary>
/// Los turnos cargados de los pacientes activos: el próximo control de UPCM, el próximo turno de Salud Familiar y
/// las derivaciones. Los usan la pantalla de turnos y los avisos del día anterior.
/// </summary>
public static class Turnos
{
    public const string ControlUpcm = "CONTROL_UPCM";
    public const string ProximoTurnoSF = "PROXIMO_TURNO_SF";
    public const string Derivacion = "DERIVACION";

    private static IQueryable<PacientePrograma> Activos(IssunneDbContext db, IReadOnlyCollection<string> sedes) =>
        db.PacienteProgramas.AsNoTracking().Where(v => sedes.Contains(v.Sede.Codigo) && v.Estado != PacientePrograma.DeBaja);

    /// <summary>
    /// Los turnos entre esas fechas, incluidas. El próximo control o turno vale solo si el paciente no volvió después
    /// de cargarlo: si vino otra vez, el que cuenta es el de esa visita. Las derivaciones, mientras no se indique si
    /// asistió.
    /// </summary>
    public static async Task<List<TurnoResponse>> ProximosAsync(IssunneDbContext db, IReadOnlyCollection<string> sedes,
        DateTime desde, DateTime hasta, CancellationToken cancellationToken)
    {
        var activos = Activos(db, sedes);
        var derivaciones = await activos.SelectMany(v => v.Derivaciones
                .Where(d => d.FechaTurno >= desde && d.FechaTurno <= hasta && d.Asistio == null),
            (v, d) => new { v.PacienteProgramaId, Tipo = Derivacion, Id = "D" + d.DerivacionId, Profesion = (string?)d.Profesion, Fecha = d.FechaTurno })
            .ToListAsync(cancellationToken);
        var controles = await activos.Where(v => v.RegistroUpcm != null).SelectMany(v => v.RegistroUpcm!.Seguimientos
                .Where(s => s.ProximoControl >= desde && s.ProximoControl <= hasta
                    && !v.RegistroUpcm.Seguimientos.Any(o => o.FechaControl > s.FechaControl)
                    && !v.RegistroUpcm.Atenciones.Any(a => !a.TurnoCancelado && a.FechaAtencion > s.FechaControl)),
            (v, s) => new { v.PacienteProgramaId, Tipo = ControlUpcm, Id = "U" + s.SeguimientoUPCMId, Profesion = (string?)null, Fecha = s.ProximoControl!.Value })
            .ToListAsync(cancellationToken);
        var turnosSF = await activos.Where(v => v.RegistroSaludFamiliar != null).SelectMany(v => v.RegistroSaludFamiliar!.Atenciones
                .Where(a => a.ProximoTurno >= desde && a.ProximoTurno <= hasta
                    && !v.RegistroSaludFamiliar.Atenciones.Any(o => !o.TurnoCancelado && o.FechaAtencion > a.FechaAtencion)),
            (v, a) => new { v.PacienteProgramaId, Tipo = ProximoTurnoSF, Id = "F" + a.AtencionSFId, Profesion = (string?)null, Fecha = a.ProximoTurno!.Value })
            .ToListAsync(cancellationToken);
        var turnos = derivaciones.Concat(controles).Concat(turnosSF).ToList();

        var ids = turnos.Select(t => t.PacienteProgramaId).Distinct().ToList();
        var personas = await db.PacienteProgramas.AsNoTracking().Where(v => ids.Contains(v.PacienteProgramaId))
            .Select(v => new { v.PacienteProgramaId, v.PacienteId, v.Paciente.Nombre, v.Paciente.Apellido, v.Paciente.DNI, Sede = v.Sede.Codigo, Programa = v.Programa.Codigo })
            .ToDictionaryAsync(v => v.PacienteProgramaId, cancellationToken);
        return turnos.Select(t => (Turno: t, Persona: personas[t.PacienteProgramaId]))
            .Select(x => new TurnoResponse(x.Turno.Tipo, x.Turno.Id, x.Persona.PacienteId, x.Persona.Nombre, x.Persona.Apellido,
                x.Persona.DNI, x.Persona.Sede, x.Persona.Programa, x.Turno.Profesion, x.Turno.Fecha.Date))
            .OrderBy(t => t.Fecha).ThenBy(t => t.Apellido).ThenBy(t => t.Nombre).ThenBy(t => t.Id).ToList();
    }

    /// <summary>
    /// Los pacientes activos de UPCM cuya última atención es la 2ª o una posterior y no tiene el próximo control. En
    /// la 1ª no hace falta: el paciente vuelve cuando tiene los estudios hechos, sin fecha. Primero los que vinieron
    /// más recientemente.
    /// </summary>
    public static async Task<List<SinProximoControlResponse>> SinProximoControlAsync(IssunneDbContext db,
        IReadOnlyCollection<string> sedes, CancellationToken cancellationToken)
    {
        // Solo los datos que usan las visitas, como en los gráficos.
        var upcm = Activos(db, sedes).Where(v => v.Programa.Codigo == Catalogo.HojaRegistroUpcm.Programa && v.RegistroUpcm != null);
        var atenciones = (await upcm.SelectMany(v => v.RegistroUpcm!.Atenciones, (v, a) => new AtencionUpcm
            {
                AtencionUPCMId = a.AtencionUPCMId, RegistroUPCMId = a.RegistroUPCMId, NumeroAtencion = a.NumeroAtencion,
                FechaAtencion = a.FechaAtencion, TurnoCancelado = a.TurnoCancelado
            }).ToListAsync(cancellationToken)).OrderBy(a => a.AtencionUPCMId).ToLookup(a => a.RegistroUPCMId);
        var seguimientos = (await upcm.SelectMany(v => v.RegistroUpcm!.Seguimientos, (v, s) => new SeguimientoUpcm
            {
                SeguimientoUPCMId = s.SeguimientoUPCMId, RegistroUPCMId = s.RegistroUPCMId, NumeroControl = s.NumeroControl,
                FechaControl = s.FechaControl, ProximoControl = s.ProximoControl
            }).ToListAsync(cancellationToken)).OrderBy(s => s.SeguimientoUPCMId).ToLookup(s => s.RegistroUPCMId);
        var pacientes = await upcm.Select(v => new
        {
            v.PacienteId, v.Paciente.Nombre, v.Paciente.Apellido, v.Paciente.DNI, Sede = v.Sede.Codigo, v.RegistroUpcm!.RegistroUPCMId
        }).ToListAsync(cancellationToken);

        return pacientes.Select(p =>
            {
                var registro = new RegistroUpcm
                {
                    RegistroUPCMId = p.RegistroUPCMId, Atenciones = atenciones[p.RegistroUPCMId].ToList(),
                    Seguimientos = seguimientos[p.RegistroUPCMId].ToList()
                };
                var ultima = Visita.De(registro).LastOrDefault(v => !v.Cancelada);
                return ultima is { Orden: >= 2 } && ultima.Seguimiento?.ProximoControl is null
                    ? new SinProximoControlResponse(p.PacienteId, p.Nombre, p.Apellido, p.DNI, p.Sede, ultima.Orden.Value, ultima.Fecha)
                    : null;
            })
            .OfType<SinProximoControlResponse>()
            .OrderByDescending(p => p.UltimaAtencion).ThenBy(p => p.Apellido).ThenBy(p => p.Nombre).ThenBy(p => p.PacienteId).ToList();
    }
}
