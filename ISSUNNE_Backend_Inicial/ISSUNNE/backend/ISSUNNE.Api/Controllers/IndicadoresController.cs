using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>Gastos de Salud Familiar, y turnos y metas de UPCM, en las sedes del usuario.</summary>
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
        var gastos = await vinculos.Where(v => v.RegistroSaludFamiliar != null)
            .SelectMany(v => v.RegistroSaludFamiliar!.Gastos, (v, g) => new
            {
                Sede = v.Sede.Codigo, g.Fecha, Registro = v.RegistroSaludFamiliar!.FechaRegistro ?? v.FechaIngreso, g.Categoria, g.Importe
            }).ToListAsync(cancellationToken);

        var registros = await vinculos.Where(v => v.Programa.Codigo == "UPCM")
            .Include(v => v.Sede).Include(v => v.RegistroUpcm!.Atenciones).Include(v => v.RegistroUpcm!.Seguimientos)
            .AsSplitQuery().ToListAsync(cancellationToken);
        var visitas = registros.Where(v => v.RegistroUpcm is not null).SelectMany(v => Visita.De(v.RegistroUpcm!),
            (v, visita) => new { Sede = v.Sede.Codigo, Mes = Mes(visita.Fecha), Visita = visita }).ToList();

        // Solo los pacientes activos, también los que todavía no tienen ningún dato cargado. Los gastos y las atenciones
        // de quienes están de baja sí cuentan: ocurrieron.
        var valoresDeMetas = await db.ValoresDeMetasAsync(sedes, cancellationToken);
        var metas = registros.Where(v => v.Estado != PacientePrograma.DeBaja).SelectMany(v => Metas.Evaluar(v.RegistroUpcm, valoresDeMetas[v.Sede.Codigo]), (v, meta) => (Sede: v.Sede.Codigo, Meta: meta));

        return Ok(new IndicadoresResponse(
            gastos.GroupBy(g => (g.Sede, Mes: Mes(g.Fecha ?? g.Registro), DelRegistro: g.Fecha is null && g.Registro is not null, g.Categoria))
                .OrderBy(g => g.Key.Mes).ThenBy(g => g.Key.Sede).ThenBy(g => g.Key.Categoria)
                .Select(g => new GastosDelMes(g.Key.Sede, g.Key.Mes, g.Key.DelRegistro, Ficha.NombreDeGasto(g.Key.Categoria),
                    g.Sum(x => x.Importe ?? 0), g.Count(), g.Count(x => x.Importe is null))).ToList(),
            visitas.GroupBy(v => (v.Sede, v.Mes)).OrderBy(g => g.Key.Mes).ThenBy(g => g.Key.Sede)
                .Select(g => new AtencionesDelMes(g.Key.Sede, g.Key.Mes,
                    g.Count(v => !v.Visita.Cancelada), g.Count(v => v.Visita.Cancelada))).ToList(),
            visitas.Where(v => v.Visita.Cancelada)
                .Select(v => (v.Sede, v.Mes, Motivo: Valores.Limpiar(v.Visita.Atencion!.MotivoAusenciaCancelacion)))
                .GroupBy(v => (v.Sede, v.Mes, Tipo: MotivoCancelacion.Clasificar(v.Motivo)))
                .OrderBy(g => g.Key.Mes).ThenBy(g => g.Key.Sede).ThenBy(g => g.Key.Tipo)
                .Select(g => new CancelacionesDelMes(g.Key.Sede, g.Key.Mes, g.Key.Tipo, g.Count(),
                    g.Select(v => v.Motivo).OfType<string>().Distinct().ToList())).ToList(),
            metas.GroupBy(m => (m.Sede, m.Meta.Codigo, m.Meta.Nombre, m.Meta.Objetivo)).OrderBy(g => g.Key.Sede)
                .Select(g => new PacientesEnMeta(g.Key.Sede, g.Key.Codigo, g.Key.Nombre, g.Key.Objetivo, g.Count(m => m.Meta.Cumple == true),
                    g.Count(m => m.Meta.Cumple == false), g.Count(m => m.Meta.Cumple is null))).ToList()));
    }

    private static string? Mes(DateTime? fecha) => fecha?.ToString("yyyy-MM");
}
