using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class PacientesController(IssunneDbContext db) : ControllerBase
{
    private static readonly Dictionary<string, string> ProgramasPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SALUD_FAMILIAR"] = "SALUD_FAMILIAR",
        ["UPCM"] = "UPCM"
    };

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PacienteResponse>>> Buscar(
        [FromQuery] string? dni, [FromQuery] string? nombre, CancellationToken cancellationToken)
    {
        var query = db.Pacientes.AsNoTracking().Include(p => p.Programas).ThenInclude(pp => pp.Programa).AsQueryable();
        if (!string.IsNullOrWhiteSpace(dni))
        {
            var dniNormalizado = NormalizarDni(dni);
            query = query.Where(p => p.DNI == dniNormalizado);
        }
        if (!string.IsNullOrWhiteSpace(nombre))
            query = query.Where(p => p.Nombre.Contains(nombre) || (p.Apellido != null && p.Apellido.Contains(nombre)));

        var pacientes = await query.OrderBy(p => p.Apellido).ThenBy(p => p.Nombre)
            .Take(100).ToListAsync(cancellationToken);
        return Ok(pacientes.Select(Mapear));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PacienteResponse>> Obtener(long id, CancellationToken cancellationToken)
    {
        var paciente = await db.Pacientes.AsNoTracking().Include(p => p.Programas)
            .ThenInclude(pp => pp.Programa).FirstOrDefaultAsync(p => p.PacienteId == id, cancellationToken);
        return paciente is null ? NotFound(new { mensaje = "No se encontró el paciente." }) : Ok(Mapear(paciente));
    }

    [HttpPost]
    public async Task<ActionResult<PacienteResponse>> Crear(CrearPacienteRequest request, CancellationToken cancellationToken)
    {
        var dni = string.IsNullOrWhiteSpace(request.DNI) ? null : NormalizarDni(request.DNI);
        if (request.DNIValidado && dni is null)
            return BadRequest(new { mensaje = "No se puede validar un DNI vacío." });

        if (request.DNIValidado && await db.Pacientes.AnyAsync(p => p.DNI == dni && p.DNIValidado, cancellationToken))
            return Conflict(new { mensaje = "Ya existe un paciente con ese DNI validado. Buscalo antes de intentar registrarlo nuevamente." });

        var codigos = request.Programas.Select(x => x.Trim().ToUpperInvariant()).Distinct().ToList();
        if (codigos.Any(x => !ProgramasPermitidos.ContainsKey(x)))
            return BadRequest(new { mensaje = "Programa inválido. Los códigos permitidos son SALUD_FAMILIAR y UPCM." });

        var programas = await db.Programas.Where(p => codigos.Contains(p.Codigo) && p.Activo).ToListAsync(cancellationToken);
        if (programas.Count != codigos.Count)
            return BadRequest(new { mensaje = "No se encontraron todos los programas solicitados en la base de datos." });

        var paciente = new Paciente
        {
            DNI = dni,
            DNIValidado = request.DNIValidado,
            Nombre = request.Nombre.Trim(),
            Apellido = string.IsNullOrWhiteSpace(request.Apellido) ? null : request.Apellido.Trim(),
            FechaNacimiento = request.FechaNacimiento?.Date,
            Sexo = request.Sexo,
            Telefono = request.Telefono,
            Email = request.Email,
            ObservacionesIdentidad = request.ObservacionesIdentidad,
            FechaAlta = DateTime.UtcNow,
            Activo = true
        };

        foreach (var programa in programas)
            paciente.Programas.Add(new PacientePrograma { ProgramaId = programa.ProgramaId, Estado = "ACTIVO" });

        db.Pacientes.Add(paciente);
        await db.SaveChangesAsync(cancellationToken);

        await db.Entry(paciente).Collection(p => p.Programas).Query().Include(pp => pp.Programa).LoadAsync(cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = paciente.PacienteId }, Mapear(paciente));
    }

    private static string NormalizarDni(string dni) => new(dni.Where(char.IsDigit).ToArray());

    private static PacienteResponse Mapear(Paciente p) => new(
        p.PacienteId, p.DNI, p.DNIValidado, p.Nombre, p.Apellido, p.FechaNacimiento,
        p.Sexo, p.Telefono, p.Email,
        p.Programas.Select(pp => new ProgramaPacienteResponse(
            pp.Programa.Codigo, pp.Programa.Nombre, pp.Estado, pp.FechaIngreso)).ToList());
}
