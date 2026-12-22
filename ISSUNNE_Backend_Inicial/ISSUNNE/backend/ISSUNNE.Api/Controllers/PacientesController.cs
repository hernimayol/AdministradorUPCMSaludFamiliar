using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>
/// Pacientes. Cada administrador de sede ve y da de alta solo pacientes de su sede, en los dos programas.
/// El administrador general (y quien tenga los dos roles de sede) trabaja con ambas.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class PacientesController(IssunneDbContext db) : ControllerBase
{
    private static readonly Dictionary<string, string> ProgramasPermitidos = new(StringComparer.OrdinalIgnoreCase)
    {
        ["SALUD_FAMILIAR"] = "SALUD_FAMILIAR",
        ["UPCM"] = "UPCM"
    };

    private const string MensajeDniDuplicado =
        "Ya existe un paciente con ese DNI validado. Buscalo antes de intentar registrarlo nuevamente.";

    // Sin datos de la otra persona: puede ser de una sede que el usuario no ve.
    private const string MensajeDniDeOtro =
        "Ese DNI validado ya lo tiene otra persona registrada. Comprobá el número: puede estar cargada dos veces.";

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<PacienteResponse>>> Buscar(
        [FromQuery] string? dni, [FromQuery] string? nombre, [FromQuery] string? programa, CancellationToken cancellationToken)
    {
        var query = PacientesVisibles();
        // Solo los que están en ese programa en alguna sede del usuario.
        if (!string.IsNullOrWhiteSpace(programa))
        {
            programa = programa.Trim().ToUpperInvariant();
            if (programa is not ("UPCM" or "SALUD_FAMILIAR"))
                return BadRequest(new { mensaje = "El programa tiene que ser UPCM o SALUD_FAMILIAR." });
            var sedes = Roles.SedesDe(User).ToList();
            query = query.Where(p => p.Programas.Any(pp => sedes.Contains(pp.Sede.Codigo) && pp.Programa.Codigo == programa));
        }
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
            new { dni = dniNormalizado, nombre, programa, pacientes = pacientes.Select(p => p.PacienteId) }, cancellationToken);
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
        var (dni, errorDni) = LeerDni(request);
        if (errorDni is not null)
            return BadRequest(new { mensaje = errorDni });

        var codigos = request.Programas
            .Where(x => !string.IsNullOrWhiteSpace(x))
            .Select(x => x.Trim().ToUpperInvariant()).Distinct().ToList();
        if (codigos.Count == 0)
            return BadRequest(new { mensaje = "El paciente debe pertenecer al menos a un programa (SALUD_FAMILIAR y/o UPCM)." });
        if (codigos.Any(x => !ProgramasPermitidos.ContainsKey(x)))
            return BadRequest(new { mensaje = "Programa inválido. Los códigos permitidos son SALUD_FAMILIAR y UPCM." });
        // Control por programa: sin uso mientras todos los usuarios sean administradores (ver Roles.cs).
        // var programasUsuario = Roles.ProgramasDe(User);
        // if (codigos.Any(x => !programasUsuario.Contains(x)))
        //     return StatusCode(StatusCodes.Status403Forbidden,
        //         new { mensaje = "No tenés permiso para registrar pacientes en alguno de los programas indicados." });

        var sedesUsuario = Roles.SedesDe(User);
        var codigoSede = string.IsNullOrWhiteSpace(request.Sede)
            ? (sedesUsuario.Count == 1 ? sedesUsuario.Single() : null)
            : request.Sede.Trim().ToUpperInvariant();
        if (codigoSede is null || !Roles.DeSede.Contains(codigoSede))
            return BadRequest(new { mensaje = "Indicá la sede: CORRIENTES o CHACO." });
        if (!sedesUsuario.Contains(codigoSede))
            return StatusCode(StatusCodes.Status403Forbidden,
                new { mensaje = "No tenés permiso para registrar pacientes en esa sede." });

        var programas = await db.Programas.Where(p => codigos.Contains(p.Codigo) && p.Activo).ToListAsync(cancellationToken);
        if (programas.Count != codigos.Count)
            return BadRequest(new { mensaje = "No se encontraron todos los programas solicitados en la base de datos." });

        var sede = await db.Sedes.FirstOrDefaultAsync(s => s.Codigo == codigoSede && s.Activo, cancellationToken);
        if (sede is null)
            return BadRequest(new { mensaje = "No se encontró la sede en la base de datos." });

        var fechaIngreso = request.FechaIngreso?.Date ?? DateTime.Today;
        var existente = request.DNIValidado
            ? await db.Pacientes.Include(p => p.Programas).FirstOrDefaultAsync(p => p.DNI == dni && p.DNIValidado, cancellationToken)
            : null;
        if (existente is not null)
            return await VincularExistente(existente, programas, sede, fechaIngreso, request.VincularExistente, cancellationToken);

        var paciente = new Paciente { FechaAlta = DateTime.UtcNow, Activo = true };
        Copiar(request, dni, paciente);

        foreach (var programa in programas)
            paciente.Programas.Add(NuevoVinculo(programa, sede, fechaIngreso));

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

        return CreatedAtAction(nameof(Obtener), new { id = paciente.PacienteId },
            Mapear(await PacientesVisibles().SingleAsync(p => p.PacienteId == paciente.PacienteId, cancellationToken)));
    }

    /// <summary>
    /// Corrige los datos personales. Reemplaza todos: lo que se envía vacío se borra.
    /// La persona es una sola aunque se atienda en las dos sedes, así que el cambio lo ven las dos.
    /// </summary>
    [HttpPut("{id:long}")]
    public async Task<IActionResult> Modificar(long id, DatosPersonalesRequest request, CancellationToken cancellationToken)
    {
        var sedes = Roles.SedesDe(User).ToList();
        var paciente = await db.Pacientes.FirstOrDefaultAsync(
            p => p.PacienteId == id && p.Programas.Any(pp => sedes.Contains(pp.Sede.Codigo)), cancellationToken);
        if (paciente is null)
            return NotFound(new { mensaje = "No se encontró el paciente." });
        var (dni, errorDni) = LeerDni(request);
        if (errorDni is not null)
            return BadRequest(new { mensaje = errorDni });
        if (request.DNIValidado && await db.Pacientes.AnyAsync(p => p.PacienteId != id && p.DNI == dni && p.DNIValidado, cancellationToken))
            return Conflict(new { mensaje = MensajeDniDeOtro });

        Copiar(request, dni, paciente);
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { mensaje = MensajeDniDeOtro }); // se registró al mismo tiempo
        }
        return NoContent();
    }

    /// <summary>
    /// El DNI validado ya está registrado: una persona puede atenderse en las dos sedes y en los dos programas.
    /// Se agregan los programas que le falten en la sede, con confirmación previa del usuario.
    /// </summary>
    private async Task<ActionResult<PacienteResponse>> VincularExistente(Paciente existente, List<Programa> programas,
        Sede sede, DateTime fechaIngreso, bool confirmado, CancellationToken cancellationToken)
    {
        var faltantes = programas.Where(p => !existente.Programas
            .Any(pp => pp.ProgramaId == p.ProgramaId && pp.SedeId == sede.SedeId)).ToList();
        if (faltantes.Count == 0)
            return Conflict(new
            {
                mensaje = existente.Programas.Any(pp => pp.SedeId == sede.SedeId && pp.Estado == PacientePrograma.DeBaja
                        && programas.Any(p => p.ProgramaId == pp.ProgramaId))
                    ? "Ese paciente ya está registrado, pero está de baja. Buscalo y reactivalo desde su ficha."
                    : MensajeDniDuplicado
            });
        if (!confirmado)
            // Sin datos de la persona: puede ser de una sede que el usuario no ve.
            return Conflict(new
            {
                mensaje = $"Ya hay una persona registrada con ese DNI. Podés agregarla a {string.Join(" y ", faltantes.Select(p => p.Nombre))} " +
                          $"en la sede {sede.Nombre}: se conservan los datos que ya tiene.",
                codigo = "DNI_YA_REGISTRADO"
            });

        foreach (var programa in faltantes)
            existente.Programas.Add(NuevoVinculo(programa, sede, fechaIngreso));
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { mensaje = MensajeDniDuplicado }); // otro usuario lo agregó al mismo tiempo
        }

        // La respuesta muestra datos que esta sede quizás nunca había visto.
        await db.RegistrarConsultaAsync("CONSULTA", "Pacientes", existente.PacienteId.ToString(), null, cancellationToken);
        return Ok(Mapear(await PacientesVisibles().SingleAsync(p => p.PacienteId == existente.PacienteId, cancellationToken)));
    }

    private static PacientePrograma NuevoVinculo(Programa programa, Sede sede, DateTime fechaIngreso) => new()
    {
        ProgramaId = programa.ProgramaId,
        SedeId = sede.SedeId,
        FechaIngreso = fechaIngreso
    };

    /// <summary>
    /// Pacientes que se atienden en alguna de las sedes del usuario. Solo se cargan los vínculos
    /// de esas sedes: Corrientes no ve si el paciente también se atiende en Chaco.
    /// </summary>
    private IQueryable<Paciente> PacientesVisibles()
    {
        var sedes = Roles.SedesDe(User).ToList();
        return db.Pacientes.AsNoTracking()
            .Where(p => p.Programas.Any(pp => sedes.Contains(pp.Sede.Codigo)))
            .Include(p => p.Programas.Where(pp => sedes.Contains(pp.Sede.Codigo))).ThenInclude(pp => pp.Programa)
            .Include(p => p.Programas.Where(pp => sedes.Contains(pp.Sede.Codigo))).ThenInclude(pp => pp.Sede);
    }

    /// <summary>Un DNI sin dígitos (por ejemplo "abc" o "--") se trata como ausente, nunca como texto vacío.</summary>
    private static (string? Dni, string? Error) LeerDni(DatosPersonalesRequest datos)
    {
        var dni = string.IsNullOrWhiteSpace(datos.DNI) ? null : NormalizarDni(datos.DNI);
        return !datos.DNIValidado ? (dni, null)
            : dni is null ? (null, "No se puede validar un DNI vacío o sin números.")
            : dni.Length is < 7 or > 8 ? (null, "Un DNI validado debe tener 7 u 8 dígitos.")
            : (dni, null);
    }

    private static void Copiar(DatosPersonalesRequest datos, string? dni, Paciente paciente)
    {
        paciente.DNI = dni;
        paciente.DNIValidado = datos.DNIValidado;
        paciente.Nombre = datos.Nombre.Trim();
        paciente.Apellido = Texto(datos.Apellido);
        paciente.FechaNacimiento = datos.FechaNacimiento?.Date;
        paciente.Sexo = Texto(datos.Sexo) is { } sexo ? Valores.Sexo(sexo) : null;
        paciente.Telefono = Texto(datos.Telefono);
        paciente.Email = Texto(datos.Email);
        paciente.ObservacionesIdentidad = Texto(datos.ObservacionesIdentidad);
    }

    private static string? Texto(string? valor) => string.IsNullOrWhiteSpace(valor) ? null : valor.Trim();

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
            pp.Programa.Codigo, pp.Programa.Nombre, pp.Sede.Codigo, pp.Estado, pp.FechaIngreso)).ToList());
}
