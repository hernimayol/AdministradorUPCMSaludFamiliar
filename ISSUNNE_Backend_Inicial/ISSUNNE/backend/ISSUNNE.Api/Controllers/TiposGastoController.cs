using System.Globalization;
using System.Text;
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
/// Los estudios y las atenciones que se pueden elegir al cargar un gasto, por sede y programa.
/// Cada usuario ve y cambia solo los de sus sedes. No se borran: se dejan de usar, para que los gastos cargados sigan teniendo nombre.
/// </summary>
[ApiController]
[Route("api/tipos-gasto")]
[Authorize(Roles = Roles.CualquierSede)]
public class TiposGastoController(IssunneDbContext db) : ControllerBase
{
    private static readonly string[] Clases = [TipoGasto.Estudio, TipoGasto.Atencion];

    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<TipoGastoSedeResponse>>> Obtener(CancellationToken cancellationToken)
    {
        var tipos = await db.TiposDeGastoAsync(Roles.SedesDe(User).ToList(), cancellationToken);
        // Las sedes en el mismo orden que en el resto del sistema.
        return Ok(tipos.OrderBy(t => Roles.DeSede.ToList().IndexOf(t.Sede.Codigo)).ThenBy(t => t.ProgramaId)
            .ThenByDescending(t => t.Clase).ThenBy(t => t.Orden).ThenBy(t => t.Nombre).Select(t => Describir(t, t.Sede.Codigo, t.Programa.Codigo)).ToList());
    }

    [HttpPost]
    public async Task<ActionResult<TipoGastoSedeResponse>> Crear(CrearTipoGastoRequest request, CancellationToken cancellationToken)
    {
        if (await SedeYPrograma(request.Sede, request.Programa, cancellationToken) is not var (sede, programa))
            return NotFound(new { mensaje = "No se encontró la sede o el programa." });
        var errores = new Dictionary<string, string>();
        var nombre = Valores.Limpiar(request.Nombre);
        var clase = Clases.FirstOrDefault(c => c.Equals(request.Clase?.Trim(), StringComparison.OrdinalIgnoreCase));
        if (clase is null)
            errores["clase"] = "Indicá si es un estudio o una atención con un profesional.";
        var existentes = await db.TiposGasto.Where(t => t.SedeId == sede.SedeId && t.ProgramaId == programa.ProgramaId).ToListAsync(cancellationToken);
        if (ErrorDeNombre(nombre, existentes, null) is { } error)
            errores["nombre"] = error;
        if (errores.Count > 0)
            return ConErrores(errores);

        var codigo = Codigo(nombre!);
        var base_ = codigo;
        for (var i = 2; existentes.Any(t => t.Codigo == codigo); i++)
            codigo = $"{base_[..Math.Min(base_.Length, 110)]}_{i}";
        var tipo = new TipoGasto
        {
            SedeId = sede.SedeId, ProgramaId = programa.ProgramaId, Codigo = codigo, Nombre = nombre!, Clase = clase!, Activo = true,
            Orden = existentes.Where(t => t.Clase == clase).Select(t => t.Orden).DefaultIfEmpty(0).Max() + 1,
        };
        db.TiposGasto.Add(tipo);
        if (await Guardar(cancellationToken) is { } conflicto)
            return conflicto;
        return Ok(Describir(tipo, sede.Codigo, programa.Codigo));
    }

    /// <summary>Para cambiarle el nombre, o dejar de usarlo y volver a usarlo.</summary>
    [HttpPut("{sede}/{programa}/{codigo}")]
    public async Task<ActionResult<TipoGastoSedeResponse>> Modificar(
        string sede, string programa, string codigo, ModificarTipoGastoRequest request, CancellationToken cancellationToken)
    {
        if (await SedeYPrograma(sede, programa, cancellationToken) is not var (s, p))
            return NotFound(new { mensaje = "No se encontró la sede o el programa." });
        var existentes = await db.TiposGasto.Where(t => t.SedeId == s.SedeId && t.ProgramaId == p.ProgramaId).ToListAsync(cancellationToken);
        if (existentes.FirstOrDefault(t => t.Codigo == codigo) is not { } tipo)
            return NotFound(new { mensaje = "No se encontró ese estudio o atención." });
        var nombre = Valores.Limpiar(request.Nombre);
        if (ErrorDeNombre(nombre, existentes, tipo) is { } error)
            return ConErrores(new() { ["nombre"] = error });
        tipo.Nombre = nombre!;
        tipo.Activo = request.Activo;
        if (await Guardar(cancellationToken) is { } conflicto)
            return conflicto;
        return Ok(Describir(tipo, s.Codigo, p.Codigo));
    }

    private async Task<(Sede, Programa)?> SedeYPrograma(string? sede, string? programa, CancellationToken cancellationToken)
    {
        if (Roles.SedesDe(User).FirstOrDefault(c => c.Equals(sede?.Trim(), StringComparison.OrdinalIgnoreCase)) is not { } codigoSede)
            return null;
        var s = await db.Sedes.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigoSede, cancellationToken);
        var codigoPrograma = programa?.Trim().ToUpperInvariant();
        var p = await db.Programas.AsNoTracking().FirstOrDefaultAsync(x => x.Codigo == codigoPrograma, cancellationToken);
        return s is null || p is null ? null : (s, p);
    }

    private static string? ErrorDeNombre(string? nombre, IEnumerable<TipoGasto> existentes, TipoGasto? propio)
    {
        if (nombre is null)
            return "Indicá el nombre.";
        if (nombre.Length > 100)
            return "Tiene que tener hasta 100 caracteres.";
        if (Catalogo.Normalizar(nombre).Length == 0)
            return "Tiene que tener letras o números.";
        if (existentes.FirstOrDefault(t => t != propio && Catalogo.Normalizar(t.Nombre) == Catalogo.Normalizar(nombre)) is { } igual)
            return igual.Activo ? "Ya hay uno con ese nombre." : "Ya hay uno con ese nombre, que se dejó de usar: volvé a usarlo.";
        return null;
    }

    /// <summary>"Eco Doppler (color)" da ECO_DOPPLER_COLOR.</summary>
    private static string Codigo(string nombre)
    {
        var resultado = new StringBuilder();
        foreach (var c in nombre.Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c))
                resultado.Append(char.ToUpper(c, CultureInfo.InvariantCulture));
            else if (CharUnicodeInfo.GetUnicodeCategory(c) != UnicodeCategory.NonSpacingMark && resultado.Length > 0 && resultado[^1] != '_')
                resultado.Append('_');
        var codigo = resultado.ToString().TrimEnd('_');
        return codigo.Length > 110 ? codigo[..110].TrimEnd('_') : codigo;
    }

    private async Task<ActionResult?> Guardar(CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
            return null;
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { mensaje = "Otra persona cambió esta lista al mismo tiempo. Actualizá la pantalla y volvé a intentarlo." });
        }
    }

    private static TipoGastoSedeResponse Describir(TipoGasto t, string sede, string programa) => new(sede, programa, t.Codigo, t.Nombre, t.Clase, t.Activo);

    private BadRequestObjectResult ConErrores(Dictionary<string, string> errores) =>
        BadRequest(new { mensaje = "Hay datos para corregir.", errores });
}
