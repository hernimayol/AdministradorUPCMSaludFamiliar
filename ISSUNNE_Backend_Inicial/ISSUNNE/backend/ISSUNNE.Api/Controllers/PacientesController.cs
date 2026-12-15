using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>
/// Pacientes. Requiere un rol de programa (SALUD_FAMILIAR y/o UPCM): cada usuario
/// ve y da de alta solo pacientes de sus programas.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierPrograma)]
public class PacientesController(IssunneDbContext db) : ControllerBase
{
    private static readonly Dictionary<string, string> ProgramasPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SALUD_FAMILIAR"] = "SALUD_FAMILIAR",
        ["UPCM"] = "UPCM"
    };

    private const string MensajeDniDuplicado =
        "Ya existe un paciente con ese DNI validado. Buscalo antes de intentar registrarlo nuevamente.";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PacienteResponse>>> Buscar(
        [FromQuery] string? dni, [FromQuery] string? nombre, CancellationToken cancellationToken)
    {
        var query = PacientesVisibles();
        string? dniNormalizado = null;
        if (!string.IsNullOrWhiteSpace(dni))
        {
            dniNormalizado = NormalizarDni(dni);
            if (dniNormalizado is null)
                return BadRequest(new { mensaje = "El DNI de búsqueda debe contener números." });
            query = query.Where(p => p.DNI == dniNormalizado);
        }
        if (!string.IsNullOrWhiteSpace(nombre))
            query = query.Where(p => p.Nombre.Contains(nombre) || (p.Apellido != null && p.Apellido.Contains(nombre)));

        var pacientes = await query.OrderBy(p => p.Apellido).ThenBy(p => p.Nombre)
            .Take(100).ToListAsync(cancellationToken);
        // La lista ya muestra datos personales: queda registrado qué se buscó y qué pacientes se vieron.
        await db.RegistrarConsultaAsync("BUSQUEDA", "Pacientes", "-",
            new { dni = dniNormalizado, nombre, pacientes = pacientes.Select(p => p.PacienteId) }, cancellationToken);
        return Ok(pacientes.Select(Mapear));
    }

    [HttpGet("{id:long}")]
    public async Task<ActionResult<PacienteResponse>> Obtener(long id, CancellationToken cancellationToken)
    {
        var paciente = await PacientesVisibles().FirstOrDefaultAsync(p => p.PacienteId == id, cancellationToken);
        if (paciente is null)
            return NotFound(new { mensaje = "No se encontró el paciente." });
        await db.RegistrarConsultaAsync("CONSULTA", "Pacientes", id.ToString(), null, cancellationToken);
        return Ok(Mapear(paciente));
    }

    [HttpPost]
    public async Task<ActionResult<PacienteResponse>> Crear(CrearPacienteRequest request, CancellationToken cancellationToken)
    {
        // Un DNI sin dígitos (por ejemplo "abc" o "--") se trata como ausente, nunca como texto vacío.
        var dni = string.IsNullOrWhiteSpace(request.DNI) ? null : NormalizarDni(request.DNI);
        if (request.DNIValidado && dni is null)
            return BadRequest(new { mensaje = "No se puede validar un DNI vacío o sin números." });
        if (request.DNIValidado && dni!.Length is < 7 or > 8)
            return BadRequest(new { mensaje = "Un DNI validado debe tener 7 u 8 dígitos." });

        if (request.DNIValidado && await db.Pacientes.AnyAsync(p => p.DNI == dni && p.DNIValidado, cancellationToken))
            return Conflict(new { mensaje = MensajeDniDuplicado });

        var codigos = request.Programas
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToUpperInvariant()).Distinct().ToList();
        if (codigos.Count == 0)
            return BadRequest(new { mensaje = "El paciente debe pertenecer al menos a un programa (SALUD_FAMILIAR y/o UPCM)." });
        if (codigos.Any(x => !ProgramasPermitidos.ContainsKey(x)))
            return BadRequest(new { mensaje = "Programa inválido. Los códigos permitidos son SALUD_FAMILIAR y UPCM." });
        var programasUsuario = Roles.ProgramasDe(User);
        if (codigos.Any(x => !programasUsuario.Contains(x)))
            return StatusCode(StatusCodes.Status403Forbidden,
                new { mensaje = "No tenés permiso para registrar pacientes en alguno de los programas indicados." });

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

        var fechaIngreso = request.FechaIngreso?.Date ?? DateTime.Today;
        foreach (var programa in programas)
            paciente.Programas.Add(new PacientePrograma
            {
                ProgramaId = programa.ProgramaId,
                Estado = "ACTIVO",
                FechaIngreso = fechaIngreso
            });

        db.Pacientes.Add(paciente);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            // Dos altas simultáneas con el mismo DNI: la verificación previa pasó en ambas,
            // pero el índice único de la base rechazó la segunda.
            return Conflict(new { mensaje = MensajeDniDuplicado });
        }

        await db.Entry(paciente).Collection(p => p.Programas).Query().Include(pp => pp.Programa).LoadAsync(cancellationToken);
        return CreatedAtAction(nameof(Obtener), new { id = paciente.PacienteId }, Mapear(paciente));
    }

    /// <summary>
    /// Pacientes que pertenecen a al menos uno de los programas del usuario. Solo se cargan
    /// los vínculos de esos programas: un usuario de UPCM no ve si el paciente está en Salud Familiar.
    /// </summary>
    private IQueryable<Paciente> PacientesVisibles()
    {
        var programas = Roles.ProgramasDe(User).ToList();
        return db.Pacientes.AsNoTracking()
            .Where(p => p.Programas.Any(pp => programas.Contains(pp.Programa.Codigo)))
            .Include(p => p.Programas.Where(pp => programas.Contains(pp.Programa.Codigo)))
            .ThenInclude(pp => pp.Programa);
    }

    /// <summary>Deja solo los dígitos del DNI. Devuelve null si no queda ninguno.</summary>
    private static string? NormalizarDni(string dni)
    {
        var digitos = new string(dni.Where(char.IsAsciiDigit).ToArray());
        return digitos.Length == 0 ? null : digitos;
    }

    private static PacienteResponse Mapear(Paciente p) => new(
        p.PacienteId, p.DNI, p.DNIValidado, p.Nombre, p.Apellido, p.FechaNacimiento,
        p.Sexo, p.Telefono, p.Email,
        p.Programas.Select(pp => new ProgramaPacienteResponse(
            pp.Programa.Codigo, pp.Programa.Nombre, pp.Estado, pp.FechaIngreso)).ToList());
}
