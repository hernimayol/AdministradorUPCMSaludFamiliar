using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>Quién cargó, modificó, borró o vio qué. Cada sede ve lo suyo; el administrador general, todo.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class AuditoriaController(IssunneDbContext db) : ControllerBase
{
    private const int PorPagina = 50;
    private static readonly string[] Acciones = ["ALTA", "MODIFICACION", "BAJA", "CONSULTA", "BUSQUEDA", "EXPORTACION", DepuradorAuditoria.Accion];

    /// <summary>De lo más nuevo a lo más viejo, de a 50.</summary>
    /// <param name="desde">Fecha de Argentina.</param>
    /// <param name="hasta">Fecha de Argentina. Incluye ese día.</param>
    /// <param name="accion">Se puede repetir para pedir varias.</param>
    /// <param name="pacienteId">Incluye las búsquedas y exportaciones en las que apareció.</param>
    /// <param name="antesDe">El "siguiente" de la respuesta anterior.</param>
    [HttpGet]
    public async Task<ActionResult<AuditoriaResponse>> Listar(
        [FromQuery] DateTime? desde, [FromQuery] DateTime? hasta, [FromQuery] long? usuarioId, [FromQuery] string[] accion,
        [FromQuery] long? pacienteId, [FromQuery] long? antesDe, CancellationToken cancellationToken)
    {
        if (accion.Except(Acciones).Any())
            return BadRequest(new { mensaje = "La acción no es válida." });
        if (new[] { desde, hasta }.Any(f => f is { Year: < 1900 or > 2200 }))
            return BadRequest(new { mensaje = "La fecha tiene un año incorrecto." });
        if (desde > hasta)
            return BadRequest(new { mensaje = "La fecha \"desde\" no puede ser posterior a \"hasta\"." });

        var consulta = Visibles(pacienteId is null
            ? db.Auditoria
            : db.Auditoria.FromSql($"""
                SELECT a.* FROM dbo.Auditoria a
                WHERE a.PacienteId = {pacienteId} OR (a.Accion IN ('BUSQUEDA','EXPORTACION') AND EXISTS (
                    SELECT 1 FROM OPENJSON(a.Detalle, '$.pacientes') p WHERE p.value = CONVERT(NVARCHAR(80), {pacienteId})))
                """));
        if (desde is not null)
        {
            var inicio = EnUtc(desde.Value);
            consulta = consulta.Where(a => a.Fecha >= inicio);
        }
        if (hasta is not null)
        {
            var fin = EnUtc(hasta.Value.Date.AddDays(1));
            consulta = consulta.Where(a => a.Fecha < fin);
        }
        if (usuarioId is not null)
            consulta = consulta.Where(a => a.UsuarioId == usuarioId);
        if (accion.Length > 0)
            consulta = consulta.Where(a => accion.Contains(a.Accion));
        if (antesDe is not null)
            consulta = consulta.Where(a => a.AuditoriaId < antesDe);

        // Uno más de los que se muestran, para saber si hay otra página.
        var registros = await consulta.AsNoTracking().OrderByDescending(a => a.AuditoriaId).Take(PorPagina + 1).ToListAsync(cancellationToken);
        var pagina = registros.Take(PorPagina).ToList();
        var respuesta = await MostrarAsync(pagina, cancellationToken);
        // También muestra datos de pacientes: queda registrado quién la vio.
        await db.RegistrarConsultaAsync("CONSULTA", "Auditoria", "-", null, cancellationToken);
        return Ok(new AuditoriaResponse(respuesta, registros.Count > PorPagina ? pagina[^1].AuditoriaId : null));
    }

    /// <summary>Los que figuran en los registros que se pueden ver, para elegir uno.</summary>
    [HttpGet("usuarios")]
    public async Task<ActionResult<IEnumerable<UsuarioAuditoriaResponse>>> Usuarios(CancellationToken cancellationToken)
    {
        var ids = Visibles(db.Auditoria).Where(a => a.UsuarioId != null).Select(a => a.UsuarioId!.Value);
        return Ok(await db.Users.Where(u => ids.Contains(u.Id)).OrderBy(u => u.Nombre)
            .Select(u => new UsuarioAuditoriaResponse(u.Id, u.Nombre)).ToListAsync(cancellationToken));
    }

    /// <summary>
    /// Una sede ve sus registros, y los de sus pacientes que hizo alguien de las dos sedes. No ve lo que hizo la otra
    /// sede, ni siquiera sobre un paciente compartido, ni los cambios de usuarios.
    /// </summary>
    private IQueryable<RegistroAuditoria> Visibles(IQueryable<RegistroAuditoria> registros)
    {
        if (User.IsInRole(Roles.Administrador))
            return registros;
        var sedes = Roles.SedesDe(User).ToList();
        var ids = db.Sedes.Where(s => sedes.Contains(s.Codigo)).Select(s => (short?)s.SedeId);
        var pacientes = db.PacienteProgramas.Where(v => sedes.Contains(v.Sede.Codigo)).Select(v => (long?)v.PacienteId);
        return registros.Where(a => (a.SedeId != null && ids.Contains(a.SedeId))
            || (a.SedeId == null && a.PacienteId != null && pacientes.Contains(a.PacienteId)));
    }

    private async Task<List<RegistroAuditoriaResponse>> MostrarAsync(List<RegistroAuditoria> registros, CancellationToken cancellationToken)
    {
        var idsPacientes = registros.Select(r => r.PacienteId).OfType<long>().Distinct().ToList();
        var pacientes = await db.Pacientes.AsNoTracking().Where(p => idsPacientes.Contains(p.PacienteId))
            .ToDictionaryAsync(p => p.PacienteId, p => p.Apellido is null ? p.Nombre : $"{p.Apellido}, {p.Nombre}", cancellationToken);
        var idsUsuarios = registros.Select(r => r.UsuarioId).Concat(registros.Select(UsuarioAfectado)).OfType<long>().Distinct().ToList();
        var usuarios = await db.Users.AsNoTracking().Where(u => idsUsuarios.Contains(u.Id))
            .ToDictionaryAsync(u => u.Id, u => u.Nombre, cancellationToken);
        var idsArchivos = registros.Where(r => r.Entidad == "Importaciones").Select(r => long.Parse(r.EntidadId)).Distinct().ToList();
        var archivos = (await db.Importaciones.Where(i => idsArchivos.Contains(i.ImportacionId))
            .Select(i => new { i.ImportacionId, i.NombreArchivo }).ToListAsync(cancellationToken))
            .ToDictionary(i => i.ImportacionId.ToString(), i => i.NombreArchivo);
        var sedes = await db.Sedes.AsNoTracking().ToDictionaryAsync(s => s.SedeId, s => s.Codigo, cancellationToken);
        var referencias = new Dictionary<(string Columna, string Id), string>();
        foreach (var p in await db.Programas.AsNoTracking().ToListAsync(cancellationToken))
            referencias[("ProgramaId", p.ProgramaId.ToString())] = p.Nombre;
        foreach (var r in await db.Roles.AsNoTracking().ToListAsync(cancellationToken))
            referencias[("RolId", r.Id.ToString())] = r.Name!;
        var metas = Metas.Todas.SelectMany(m => m.Limites).ToDictionary(l => l.Codigo, l => l.Titulo);

        return registros.Select(r => new RegistroAuditoriaResponse(
            r.AuditoriaId, DateTime.SpecifyKind(r.Fecha, DateTimeKind.Utc),
            r.UsuarioId is { } id ? usuarios.GetValueOrDefault(id) : null,
            r.Accion, LectorAuditoria.Tabla(r.Entidad), Sobre(r), r.PacienteId,
            r.SedeId is { } sede ? sedes.GetValueOrDefault(sede) : null,
            LectorAuditoria.Datos(r.Entidad, r.Accion, r.Detalle, referencias))).ToList();

        string? Sobre(RegistroAuditoria r) => r.Entidad switch
        {
            "Importaciones" => archivos.GetValueOrDefault(r.EntidadId),
            // El Id de una meta es "sede-código".
            "MetasUPCM" => metas.GetValueOrDefault(r.EntidadId[(r.EntidadId.IndexOf('-') + 1)..]),
            _ when r.PacienteId is { } paciente => pacientes.GetValueOrDefault(paciente),
            _ when UsuarioAfectado(r) is { } usuario => usuarios.GetValueOrDefault(usuario),
            _ => null
        };
    }

    /// <summary>En los cambios de usuarios, a quién se los hicieron. El Id de un perfil es "usuario-rol".</summary>
    private static long? UsuarioAfectado(RegistroAuditoria r) =>
        r.Entidad is "Usuarios" or "UsuarioRoles" && long.TryParse(r.EntidadId.Split('-')[0], out var id) ? id : null;

    private static DateTime EnUtc(DateTime fecha) =>
        TimeZoneInfo.ConvertTimeToUtc(DateTime.SpecifyKind(fecha.Date, DateTimeKind.Unspecified), LectorAuditoria.Zona);
}
