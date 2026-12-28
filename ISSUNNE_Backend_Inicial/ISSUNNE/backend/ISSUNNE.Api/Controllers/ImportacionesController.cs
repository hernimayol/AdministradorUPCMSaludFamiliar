using System.Text.Json;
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
/// Importación de planillas Excel en dos pasos: al subir el archivo se revisa fila por fila, y recién al confirmar
/// se cargan los pacientes. Cada administrador importa solo a su sede.
/// </summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class ImportacionesController(IssunneDbContext db, Importador importador, Avisos avisos,
    ILogger<ImportacionesController> logger) : ControllerBase
{
    private const int MaximoBytes = 10 * 1024 * 1024;

    /// <summary>Lo que se guarda en Importacion.Observaciones.</summary>
    private sealed record Hojas(List<HojaLeida> Leidas, List<HojaIgnorada> Ignoradas);

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<ImportacionResumen>>> Listar(CancellationToken cancellationToken) =>
        Ok((await Visibles().AsNoTracking().OrderByDescending(i => i.ImportacionId).Take(50).ToListAsync(cancellationToken)).Select(Resumir));

    [HttpGet("{id:long}")]
    public async Task<ActionResult<ImportacionResponse>> Obtener(long id, CancellationToken cancellationToken)
    {
        var importacion = await Visibles().AsNoTracking().Include(i => i.Filas).FirstOrDefaultAsync(i => i.ImportacionId == id, cancellationToken);
        return importacion is null ? NoExiste() : Ok(await ResponderAsync(importacion, cancellationToken));
    }

    /// <summary>Lee y revisa el archivo. Todavía no carga ningún paciente.</summary>
    [HttpPost]
    [RequestSizeLimit(MaximoBytes)]
    public async Task<ActionResult<ImportacionResponse>> Subir(IFormFile archivo, [FromForm] string? sede, CancellationToken cancellationToken)
    {
        var sedesUsuario = Roles.SedesDe(User);
        var codigo = string.IsNullOrWhiteSpace(sede)
            ? (sedesUsuario.Count == 1 ? sedesUsuario.Single() : null)
            : sede.Trim().ToUpperInvariant();
        if (codigo is null || !Roles.DeSede.Contains(codigo))
            return BadRequest(new { mensaje = "Indicá de qué sede son los datos: CORRIENTES o CHACO." });
        if (!sedesUsuario.Contains(codigo))
            return StatusCode(StatusCodes.Status403Forbidden, new { mensaje = "No tenés permiso para importar datos a esa sede." });
        var datosSede = await db.Sedes.AsNoTracking().FirstOrDefaultAsync(s => s.Codigo == codigo && s.Activo, cancellationToken);
        if (datosSede is null)
            return BadRequest(new { mensaje = "No se encontró la sede en la base de datos." });

        Lectura lectura;
        try
        {
            using var memoria = new MemoryStream();
            await archivo.CopyToAsync(memoria, cancellationToken);
            lectura = LectorPlanilla.Leer(memoria);
        }
        catch (PlanillaInvalidaException ex)
        {
            return BadRequest(new { mensaje = ex.Message });
        }

        var nombre = Path.GetFileName(archivo.FileName);
        var importacion = new Importacion
        {
            NombreArchivo = nombre.Length > 260 ? nombre[^260..] : nombre,
            SedeId = datosSede.SedeId,
            FechaImportacion = DateTime.UtcNow,
            UsuarioId = long.Parse(User.FindFirst("sub")!.Value),
            Observaciones = JsonSerializer.Serialize(new Hojas(lectura.Hojas, lectura.Ignoradas), Importador.Json),
            Filas = lectura.Filas.Select(f => new FilaImportacion
            {
                Hoja = f.NombreHoja,
                TipoHoja = f.Hoja.Tipo.ToString(),
                NumeroFilaOrigen = f.Numero,
                DNIOrigen = Cortar(f.Valores.GetValueOrDefault("dni"), 40),
                IdentificadorOrigen = Cortar(f.Valores.GetValueOrDefault("id"), 100),
                DatosOriginales = JsonSerializer.Serialize(f.Valores, Importador.Json)
            }).ToList()
        };
        await RevisarAsync(importacion, datosSede, cancellationToken);
        db.Importaciones.Add(importacion);
        await db.SaveChangesAsync(cancellationToken);
        await AvisarAsync(importacion);
        importacion.Sede = datosSede;
        return CreatedAtAction(nameof(Obtener), new { id = importacion.ImportacionId }, await ResponderAsync(importacion, cancellationToken));
    }

    /// <summary>Corrige o excluye una fila y vuelve a revisar todo el archivo: una corrección puede resolver otras filas.</summary>
    [HttpPut("{id:long}/filas/{filaId:long}")]
    public async Task<ActionResult<ImportacionResponse>> Corregir(long id, long filaId, CorregirFilaRequest request, CancellationToken cancellationToken)
    {
        var importacion = await Visibles().AsNoTracking().Include(i => i.Filas).FirstOrDefaultAsync(i => i.ImportacionId == id, cancellationToken);
        var fila = importacion?.Filas.FirstOrDefault(f => f.FilaImportacionId == filaId);
        if (importacion is null || fila is null) return NoExiste();
        if (importacion.Estado != Importacion.Pendiente) return YaCerrada();

        var hoja = Importador.HojaDe(fila);
        if (request.Valores.Keys.FirstOrDefault(clave => hoja.PorClave(clave) is null) is { } desconocida)
            return BadRequest(new { mensaje = $"La columna {desconocida} no existe en esta hoja." });
        if (request.Valores.Count > 0)
        {
            var correcciones = fila.Correcciones is null ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(fila.Correcciones)!;
            foreach (var (clave, valor) in request.Valores)
                correcciones[clave] = valor?.Trim() ?? "";
            fila.Correcciones = JsonSerializer.Serialize(correcciones, Importador.Json);
        }
        fila.EstadoValidacion = request.Excluida ? FilaImportacion.Excluida : FilaImportacion.Aceptada;

        var sede = importacion.Sede;
        await RevisarAsync(importacion, sede, cancellationToken);
        db.Update(importacion); // no llega a la sede: se quitó para no marcarla como modificada
        if (await GuardarAsync(cancellationToken) is { } error) return error;
        await AvisarAsync(importacion);
        return Ok(await ResponderConSedeAsync(importacion, sede, cancellationToken));
    }

    /// <summary>Carga las filas aceptadas. Las observadas y las excluidas no se cargan.</summary>
    [HttpPost("{id:long}/confirmar")]
    public async Task<ActionResult<ImportacionResponse>> Confirmar(long id, CancellationToken cancellationToken)
    {
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        // De a una por vez: dos importaciones simultáneas podrían crear dos veces al mismo paciente.
        await db.EsperarTurnoAsync(cancellationToken);

        var importacion = await Visibles().Include(i => i.Filas).FirstOrDefaultAsync(i => i.ImportacionId == id, cancellationToken);
        if (importacion is null) return NoExiste();
        if (importacion.Estado != Importacion.Pendiente) return YaCerrada();

        // Se vuelve a revisar: pudo haber cambios desde que se subió el archivo.
        var pacientes = await importador.EvaluarAsync(importacion.Filas.ToList(), importacion.Sede, cancellationToken);
        if (pacientes.Count == 0)
            return BadRequest(new { mensaje = "No hay filas para cargar: corregí las observadas o cancelá la importación." });
        foreach (var (fila, paciente) in pacientes)
            fila.Paciente = paciente;
        Contar(importacion);
        importacion.Estado = Importacion.Confirmada;

        if (await GuardarAsync(cancellationToken) is { } error) return error;
        var respuesta = await ResponderAsync(importacion, cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
        await AvisarAsync(importacion);
        return Ok(respuesta);
    }

    /// <summary>Descarta la importación y borra las filas, que tienen datos de pacientes.</summary>
    [HttpPost("{id:long}/cancelar")]
    public async Task<IActionResult> Cancelar(long id, CancellationToken cancellationToken)
    {
        var importacion = await Visibles().Include(i => i.Filas).FirstOrDefaultAsync(i => i.ImportacionId == id, cancellationToken);
        if (importacion is null) return NoExiste();
        if (importacion.Estado != Importacion.Pendiente) return YaCerrada();
        importacion.Estado = Importacion.Cancelada;
        db.FilasImportacion.RemoveRange(importacion.Filas);
        if (await GuardarAsync(cancellationToken) is { } error) return error;
        await AvisarAsync(importacion);
        return NoContent();
    }

    /// <summary>El aviso de filas con errores. Si falla, la importación ya quedó guardada: solo se registra en el log.</summary>
    private async Task AvisarAsync(Importacion importacion)
    {
        try
        {
            await avisos.ImportacionAsync(importacion, CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogError(ISSUNNE.Api.Monitoreo.Errores.ParaRegistrar(e), "No se pudo actualizar el aviso de la importación {Id}.", importacion.ImportacionId);
        }
    }

    /// <summary>Completa el resultado de cada fila y descarta los pacientes armados para revisarlas.</summary>
    private async Task RevisarAsync(Importacion importacion, Sede sede, CancellationToken cancellationToken)
    {
        await importador.EvaluarAsync(importacion.Filas.ToList(), sede, cancellationToken);
        db.ChangeTracker.Clear();
        importacion.Sede = null!;
        Contar(importacion);
    }

    private static void Contar(Importacion importacion)
    {
        importacion.TotalFilas = importacion.Filas.Count;
        importacion.FilasAceptadas = importacion.Filas.Count(f => f.EstadoValidacion == FilaImportacion.Aceptada);
        importacion.FilasObservadas = importacion.Filas.Count(f => f.EstadoValidacion == FilaImportacion.Observada);
    }

    /// <summary>Devuelve un 409 si otra persona cambió lo mismo mientras tanto. Null si se guardó.</summary>
    private async Task<ObjectResult?> GuardarAsync(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateConcurrencyException)
        {
            return Conflict(new { mensaje = "Otra persona confirmó o canceló esta importación al mismo tiempo." });
        }
        catch (DbUpdateException ex) when (ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { mensaje = "Otra persona registró a uno de los pacientes al mismo tiempo. Volvé a intentarlo." });
        }
    }

    private IQueryable<Importacion> Visibles()
    {
        var sedes = Roles.SedesDe(User).ToList();
        return db.Importaciones.Include(i => i.Sede).Where(i => sedes.Contains(i.Sede.Codigo));
    }

    private NotFoundObjectResult NoExiste() => NotFound(new { mensaje = "No se encontró la importación." });
    private ConflictObjectResult YaCerrada() => Conflict(new { mensaje = "Esta importación ya se confirmó o se canceló." });

    private Task<ImportacionResponse> ResponderConSedeAsync(Importacion importacion, Sede sede, CancellationToken cancellationToken)
    {
        importacion.Sede = sede;
        return ResponderAsync(importacion, cancellationToken);
    }

    /// <summary>Muestra datos de pacientes: queda registrado quién los vio.</summary>
    private async Task<ImportacionResponse> ResponderAsync(Importacion importacion, CancellationToken cancellationToken)
    {
        var respuesta = Mapear(importacion);
        db.ChangeTracker.Clear();
        await db.RegistrarConsultaAsync("CONSULTA", "Importaciones", importacion.ImportacionId.ToString(), null, cancellationToken,
            importacion.Sede.Codigo);
        return respuesta;
    }

    private static ImportacionResponse Mapear(Importacion importacion)
    {
        var hojas = JsonSerializer.Deserialize<Hojas>(importacion.Observaciones!, Importador.Json)!;
        var filas = importacion.Filas.Select(f =>
        {
            var evaluacion = JsonSerializer.Deserialize<Evaluacion>(f.MensajeValidacion!, Importador.Json)!;
            IReadOnlyCollection<string> corregidas = f.Correcciones is null
                ? [] : JsonSerializer.Deserialize<Dictionary<string, string>>(f.Correcciones)!.Keys;
            return new FilaResponse(f.FilaImportacionId, f.Hoja, f.NumeroFilaOrigen, f.EstadoValidacion, evaluacion.Accion,
                Importador.ValoresDe(f), corregidas, evaluacion.Mensajes, f.PacienteId);
        }).OrderBy(f => hojas.Leidas.FindIndex(h => h.Nombre == f.Hoja)).ThenBy(f => f.Numero).ToList();

        return new ImportacionResponse(Resumir(importacion), hojas.Leidas.Select(h =>
        {
            var conDatos = filas.Where(f => f.Hoja == h.Nombre).SelectMany(f => f.Valores.Keys).ToHashSet();
            return new HojaResponse(h.Nombre, h.Tipo.ToString(), h.Filas, Catalogo.Hojas.Single(c => c.Tipo == h.Tipo).Columnas
                // DNI, nombre y apellido van siempre, para poder completarlos.
                .Where(c => conDatos.Contains(c.Clave) || c.Clave is "dni" or "nombre" or "apellido")
                .Select(c => new ColumnaResponse(c.Clave, c.Titulo, c.Tipo.ToString(), c.Opciones)).ToList(), h.ColumnasIgnoradas);
        }).ToList(), hojas.Ignoradas, filas);
    }

    private static ImportacionResumen Resumir(Importacion i) => new(i.ImportacionId, i.NombreArchivo, i.Sede.Codigo,
        DateTime.SpecifyKind(i.FechaImportacion, DateTimeKind.Utc), i.Estado, i.TotalFilas ?? 0, i.FilasAceptadas ?? 0, i.FilasObservadas ?? 0);

    private static string? Cortar(string? texto, int maximo) => texto?.Length > maximo ? texto[..maximo] : texto;
}
