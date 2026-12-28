using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Data;

/// <summary>Los pacientes de UPCM a los que les toca repetir la HbA1c. Los usan la pantalla y el aviso diario.</summary>
public static class PendientesHbA1c
{
    private static readonly string[] Orden = [ControlHbA1c.Vencida, ControlHbA1c.Proxima, ControlHbA1c.SinDato];

    /// <summary>
    /// Los activos con la HbA1c vencida, que vence en los próximos 30 días, o que tienen DM2 y nunca se midieron (o la
    /// última no tiene fecha). Primero las vencidas, de la más atrasada a la menos.
    /// </summary>
    public static async Task<List<HbA1cPendienteResponse>> ListarAsync(IssunneDbContext db, IReadOnlyCollection<string> sedes,
        DateTime hoy, CancellationToken cancellationToken)
    {
        // Solo los datos que se usan, como en los gráficos: las filas completas tienen muchos textos largos.
        var vinculos = db.PacienteProgramas.AsNoTracking().Where(v => sedes.Contains(v.Sede.Codigo)
            && v.Programa.Codigo == Catalogo.HojaRegistroUpcm.Programa && v.Estado != PacientePrograma.DeBaja);
        var controles = (await vinculos.Where(v => v.RegistroUpcm != null)
            .SelectMany(v => v.RegistroUpcm!.Seguimientos.Where(s => s.HbA1c != null), (v, s) => new SeguimientoUpcm
            {
                SeguimientoUPCMId = s.SeguimientoUPCMId, RegistroUPCMId = s.RegistroUPCMId, NumeroControl = s.NumeroControl,
                FechaControl = s.FechaControl, HbA1c = s.HbA1c
            }).ToListAsync(cancellationToken)).ToLookup(s => s.RegistroUPCMId);
        var dm2 = (await vinculos.Where(v => v.RegistroUpcm != null)
            .SelectMany(v => v.RegistroUpcm!.Factores.Where(f => f.CodigoFactor == ControlHbA1c.FactorDm2), (v, f) => new FactorRiesgoUpcm
            {
                FactorRiesgoId = f.FactorRiesgoId, RegistroUPCMId = f.RegistroUPCMId, CodigoFactor = f.CodigoFactor, Presente = f.Presente
            }).ToListAsync(cancellationToken)).ToLookup(f => f.RegistroUPCMId);
        var pacientes = await vinculos.Select(v => new
        {
            v.PacienteId, v.PacienteProgramaId, v.Paciente.Nombre, v.Paciente.Apellido, v.Paciente.DNI, Sede = v.Sede.Codigo,
            Registro = v.RegistroUpcm == null ? null : new RegistroUpcm
            {
                RegistroUPCMId = v.RegistroUpcm.RegistroUPCMId, FechaIngreso = v.RegistroUpcm.FechaIngreso,
                HbA1cInicial = v.RegistroUpcm.HbA1cInicial, MetaHbA1c = v.RegistroUpcm.MetaHbA1c,
                MotivoMetaHbA1c = v.RegistroUpcm.MotivoMetaHbA1c
            }
        }).ToListAsync(cancellationToken);
        var metas = await db.ValoresDeMetasAsync(sedes, cancellationToken);

        return pacientes.Select(p =>
            {
                if (p.Registro is { } r)
                {
                    r.Seguimientos = controles[r.RegistroUPCMId].ToList();
                    r.Factores = dm2[r.RegistroUPCMId].ToList();
                }
                return metas.GetValueOrDefault(p.Sede)?.GetValueOrDefault(Metas.HbA1c) is { } metaSede and > 0
                    ? new HbA1cPendienteResponse(p.PacienteId, p.PacienteProgramaId, p.Nombre, p.Apellido, p.DNI, p.Sede,
                        ControlHbA1c.Evaluar(p.Registro, metaSede, false, hoy))
                    : null;
            })
            .OfType<HbA1cPendienteResponse>().Where(p => Orden.Contains(p.Control.Estado))
            .OrderBy(p => Array.IndexOf(Orden, p.Control.Estado)).ThenBy(p => p.Control.Proxima)
            .ThenBy(p => p.Apellido).ThenBy(p => p.Nombre).ThenBy(p => p.PacienteId).ToList();
    }
}
