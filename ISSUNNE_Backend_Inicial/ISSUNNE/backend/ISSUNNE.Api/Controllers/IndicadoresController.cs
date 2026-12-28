using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>Gastos y turnos de los dos programas, y metas de UPCM, ingresos, bajas y derivaciones, en las sedes del usuario.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class IndicadoresController(IssunneDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IndicadoresResponse>> Obtener(CancellationToken cancellationToken)
    {
        var sedes = Roles.SedesDe(User).ToList();
        var vinculos = db.PacienteProgramas.AsNoTracking().Where(v => sedes.Contains(v.Sede.Codigo));

        // Los gastos importados no tienen fecha: se usa la de registro del paciente, y se informa cuáles son.
        var gastos = (await vinculos.Where(v => v.RegistroSaludFamiliar != null)
            .SelectMany(v => v.RegistroSaludFamiliar!.Gastos, (v, g) => new
            {
                Sede = v.Sede.Codigo, Programa = v.Programa.Codigo, g.Fecha, Registro = v.RegistroSaludFamiliar!.FechaRegistro ?? v.FechaIngreso, g.Categoria, g.Importe
            }).ToListAsync(cancellationToken))
            .Concat(await vinculos.Where(v => v.RegistroUpcm != null)
            .SelectMany(v => v.RegistroUpcm!.Gastos, (v, g) => new
            {
                Sede = v.Sede.Codigo, Programa = v.Programa.Codigo, g.Fecha, Registro = v.RegistroUpcm!.FechaIngreso ?? v.FechaIngreso, g.Categoria, g.Importe
            }).ToListAsync(cancellationToken)).ToList();
        var tipos = (await db.TiposDeGastoAsync(sedes, cancellationToken)).ToDictionary(t => (t.Sede.Codigo, t.Programa.Codigo, t.Codigo));

        // Solo los datos que usan las visitas y las metas, en tres listas sin ordenar que se juntan acá. Con las filas
        // completas, que tienen muchos textos largos, SQL Server pide mucha memoria para ordenarlas, y si el servidor
        // tiene poca la consulta espera hasta que se libere.
        var upcm = vinculos.Where(v => v.Programa.Codigo == "UPCM");
        var atenciones = (await upcm.Where(v => v.RegistroUpcm != null).SelectMany(v => v.RegistroUpcm!.Atenciones, (v, a) => new AtencionUpcm
            {
                AtencionUPCMId = a.AtencionUPCMId, RegistroUPCMId = a.RegistroUPCMId, NumeroAtencion = a.NumeroAtencion,
                FechaAtencion = a.FechaAtencion, TurnoCancelado = a.TurnoCancelado,
                MotivoAusenciaCancelacion = a.TurnoCancelado ? a.MotivoAusenciaCancelacion : null
            }).ToListAsync(cancellationToken))
            .OrderBy(a => a.AtencionUPCMId).ToLookup(a => a.RegistroUPCMId);
        var seguimientos = (await upcm.Where(v => v.RegistroUpcm != null).SelectMany(v => v.RegistroUpcm!.Seguimientos, (v, x) => new SeguimientoUpcm
            {
                SeguimientoUPCMId = x.SeguimientoUPCMId, RegistroUPCMId = x.RegistroUPCMId, NumeroControl = x.NumeroControl,
                FechaControl = x.FechaControl, PAS = x.PAS, PAD = x.PAD, HbA1c = x.HbA1c, LDL = x.LDL, Trigliceridos = x.Trigliceridos,
                ActividadFisicaMinSemana = x.ActividadFisicaMinSemana, AdherenciaPorcentaje = x.AdherenciaPorcentaje
            }).ToListAsync(cancellationToken))
            .OrderBy(x => x.SeguimientoUPCMId).ToLookup(x => x.RegistroUPCMId);
        var registros = (await upcm.Select(v => new
            {
                Sede = v.Sede.Codigo, v.Estado,
                Registro = v.RegistroUpcm == null ? null : new RegistroUpcm
                {
                    RegistroUPCMId = v.RegistroUpcm.RegistroUPCMId, FechaIngreso = v.RegistroUpcm.FechaIngreso,
                    PASInicial = v.RegistroUpcm.PASInicial, PADInicial = v.RegistroUpcm.PADInicial, HbA1cInicial = v.RegistroUpcm.HbA1cInicial,
                    LDLInicial = v.RegistroUpcm.LDLInicial, TrigliceridosIniciales = v.RegistroUpcm.TrigliceridosIniciales,
                    MetaHbA1c = v.RegistroUpcm.MetaHbA1c
                }
            }).ToListAsync(cancellationToken))
            .Select(v =>
            {
                if (v.Registro is { } r)
                {
                    r.Atenciones = atenciones[r.RegistroUPCMId].ToList();
                    r.Seguimientos = seguimientos[r.RegistroUPCMId].ToList();
                }
                return (v.Sede, v.Estado, RegistroUpcm: v.Registro);
            }).ToList();
        var consultas = await vinculos.Where(v => v.RegistroSaludFamiliar != null)
            .SelectMany(v => v.RegistroSaludFamiliar!.Atenciones, (v, a) => new
            {
                Sede = v.Sede.Codigo, a.FechaAtencion, a.TurnoCancelado, a.MotivoAusenciaCancelacion
            }).ToListAsync(cancellationToken);
        var visitas = registros.Where(v => v.RegistroUpcm is not null).SelectMany(v => Visita.De(v.RegistroUpcm!),
                (v, visita) => new
                {
                    v.Sede, Programa = "UPCM", Mes = Mes(visita.Fecha), visita.Cancelada,
                    Motivo = visita.Atencion?.MotivoAusenciaCancelacion
                })
            .Concat(consultas.Select(c => new
            {
                c.Sede, Programa = "SALUD_FAMILIAR", Mes = Mes(c.FechaAtencion), Cancelada = c.TurnoCancelado,
                Motivo = c.MotivoAusenciaCancelacion
            })).ToList();

        // Solo los pacientes activos, también los que todavía no tienen ningún dato cargado. Los gastos y las atenciones
        // de quienes están de baja sí cuentan: ocurrieron.
        var valoresDeMetas = await db.ValoresDeMetasAsync(sedes, cancellationToken);
        var metas = registros.Where(v => v.Estado != PacientePrograma.DeBaja).SelectMany(v => Metas.Evaluar(v.RegistroUpcm, valoresDeMetas[v.Sede]), (v, meta) => (v.Sede, Meta: meta));

        var programas = await vinculos.Select(v => new
        {
            Sede = v.Sede.Codigo, Programa = v.Programa.Codigo, v.FechaIngreso,
            DeBaja = v.Estado == PacientePrograma.DeBaja, v.FechaEgreso
        }).ToListAsync(cancellationToken);
        var movimientos = programas.Select(p => (p.Sede, p.Programa, Mes: Mes(p.FechaIngreso), Ingresos: 1, Bajas: 0))
            .Concat(programas.Where(p => p.DeBaja).Select(p => (p.Sede, p.Programa, Mes: Mes(p.FechaEgreso), Ingresos: 0, Bajas: 1)))
            .GroupBy(m => (m.Sede, m.Programa, m.Mes)).OrderBy(g => g.Key.Mes).ThenBy(g => g.Key.Sede).ThenBy(g => g.Key.Programa)
            .Select(g => new MovimientosDelMes(g.Key.Sede, g.Key.Programa, g.Key.Mes, g.Sum(m => m.Ingresos), g.Sum(m => m.Bajas)))
            .ToList();

        var derivaciones = await vinculos.SelectMany(v => v.Derivaciones, (v, d) => new { Sede = v.Sede.Codigo, Programa = v.Programa.Codigo, d.Profesion, d.FechaTurno, d.Asistio })
            .ToListAsync(cancellationToken);
        // La profesión es texto libre: se agrupan las que solo difieren en mayúsculas o tildes.
        var profesiones = derivaciones.GroupBy(d => Catalogo.Normalizar(d.Profesion)).ToDictionary(g => g.Key,
            g => g.GroupBy(d => d.Profesion.Trim()).OrderByDescending(x => x.Count()).ThenBy(x => x.Key, StringComparer.Ordinal).First().Key);

        return Ok(new IndicadoresResponse(
            gastos.GroupBy(g => (g.Sede, g.Programa, Mes: Mes(g.Fecha ?? g.Registro), DelRegistro: g.Fecha is null && g.Registro is not null, g.Categoria))
                .Select(g => (Grupo: g, Tipo: tipos.GetValueOrDefault((g.Key.Sede, g.Key.Programa, g.Key.Categoria))))
                .OrderBy(x => x.Grupo.Key.Mes).ThenBy(x => x.Grupo.Key.Sede).ThenBy(x => x.Grupo.Key.Programa)
                .ThenByDescending(x => x.Tipo?.Clase ?? TipoGasto.Estudio).ThenBy(x => x.Tipo?.Orden).ThenBy(x => x.Grupo.Key.Categoria)
                .Select(x => new GastosDelMes(x.Grupo.Key.Sede, x.Grupo.Key.Programa, x.Grupo.Key.Mes, x.Grupo.Key.DelRegistro,
                    x.Tipo?.Clase ?? TipoGasto.Estudio, x.Tipo?.Nombre ?? Ficha.NombreDeGasto(x.Grupo.Key.Categoria),
                    x.Grupo.Sum(g => g.Importe ?? 0), x.Grupo.Count(), x.Grupo.Count(g => g.Importe is null))).ToList(),
            visitas.GroupBy(v => (v.Sede, v.Programa, v.Mes)).OrderBy(g => g.Key.Mes).ThenBy(g => g.Key.Sede).ThenBy(g => g.Key.Programa)
                .Select(g => new AtencionesDelMes(g.Key.Sede, g.Key.Programa, g.Key.Mes,
                    g.Count(v => !v.Cancelada), g.Count(v => v.Cancelada))).ToList(),
            visitas.Where(v => v.Cancelada)
                .Select(v => (v.Sede, v.Programa, v.Mes, Motivo: Valores.Limpiar(v.Motivo)))
                .GroupBy(v => (v.Sede, v.Programa, v.Mes, Tipo: MotivoCancelacion.Clasificar(v.Motivo)))
                .OrderBy(g => g.Key.Mes).ThenBy(g => g.Key.Sede).ThenBy(g => g.Key.Programa).ThenBy(g => g.Key.Tipo)
                .Select(g => new CancelacionesDelMes(g.Key.Sede, g.Key.Programa, g.Key.Mes, g.Key.Tipo, g.Count(),
                    g.Select(v => v.Motivo).OfType<string>().Distinct().ToList())).ToList(),
            // Cada paciente se compara con su meta, que puede ser propia (HbA1c); el título es el objetivo de la sede.
            metas.GroupBy(m => (m.Sede, m.Meta.Codigo, m.Meta.Nombre)).OrderBy(g => g.Key.Sede)
                .Select(g => new PacientesEnMeta(g.Key.Sede, g.Key.Codigo, g.Key.Nombre,
                    Metas.Objetivo(Metas.Todas.First(m => m.Codigo == g.Key.Codigo), valoresDeMetas[g.Key.Sede]), g.Count(m => m.Meta.Cumple == true),
                    g.Count(m => m.Meta.Cumple == false), g.Count(m => m.Meta.Cumple is null))).ToList(),
            movimientos,
            derivaciones.GroupBy(d => (d.Sede, d.Programa, Mes: Mes(d.FechaTurno), Profesion: profesiones[Catalogo.Normalizar(d.Profesion)]))
                .OrderBy(g => g.Key.Mes).ThenBy(g => g.Key.Sede).ThenBy(g => g.Key.Programa).ThenBy(g => g.Key.Profesion)
                .Select(g => new DerivacionesDelMes(g.Key.Sede, g.Key.Programa, g.Key.Mes, g.Key.Profesion,
                    g.Count(d => d.Asistio == true), g.Count(d => d.Asistio == false), g.Count(d => d.Asistio is null))).ToList()));
    }

    private static string? Mes(DateTime? fecha) => fecha?.ToString("yyyy-MM");
}
