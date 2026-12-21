using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>Las metas de UPCM. Cada usuario ve y cambia solo las de sus sedes.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.CualquierSede)]
public class MetasController(IssunneDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<MetasDeSedeResponse>>> Obtener(CancellationToken cancellationToken)
    {
        var valores = await db.ValoresDeMetasAsync(Roles.SedesDe(User).ToList(), cancellationToken);
        // En el mismo orden en que se muestran las sedes en el resto del sistema.
        return Ok(Roles.DeSede.Where(valores.ContainsKey).Select(s => Describir(s, valores[s])).ToList());
    }

    [HttpPut("{sede}")]
    public async Task<ActionResult<MetasDeSedeResponse>> Guardar(string sede, GuardarMetasRequest request, CancellationToken cancellationToken)
    {
        if (Roles.SedesDe(User).FirstOrDefault(s => s.Equals(sede, StringComparison.OrdinalIgnoreCase)) is not { } codigoSede)
            return NotFound(new { mensaje = "No se encontró la sede." });
        var metas = await db.Metas.Where(m => m.Sede.Codigo == codigoSede).ToDictionaryAsync(m => m.Codigo, cancellationToken);
        var limites = Metas.Todas.SelectMany(m => m.Limites).ToDictionary(l => l.Codigo);
        var errores = new Dictionary<string, string>();
        foreach (var (codigo, enviado) in request.Valores)
        {
            if (!limites.TryGetValue(codigo, out var limite))
            {
                errores[codigo] = "Esa meta no existe.";
                continue;
            }
            var columna = limite.Columna;
            var minimo = Math.Max(1, columna.Minimo); // una meta en cero la cumplirían todos, o nadie
            if (enviado is not { } valor)
                errores[codigo] = "Indicá un número.";
            else if (valor < minimo || valor > columna.Maximo)
                errores[codigo] = $"Tiene que estar entre {Valores.Mostrar(minimo)} y {Valores.Mostrar(columna.Maximo)}.";
            else if (columna.Tipo == TipoDato.Entero && valor != decimal.Truncate(valor))
                errores[codigo] = "Tiene que ser un número entero.";
            else
                metas[codigo].Valor = decimal.Round(valor, 2, MidpointRounding.AwayFromZero);
        }
        if (errores.Count == 0 && metas["PAD"].Valor >= metas["PAS"].Valor)
            errores[request.Valores.ContainsKey("PAD") ? "PAD" : "PAS"] = "La diastólica tiene que ser menor que la sistólica.";
        if (errores.Count > 0)
            return BadRequest(new { mensaje = "Hay datos para corregir.", errores });

        await db.SaveChangesAsync(cancellationToken);
        return Ok(Describir(codigoSede, metas.ToDictionary(m => m.Key, m => m.Value.Valor)));
    }

    private static MetasDeSedeResponse Describir(string sede, IReadOnlyDictionary<string, decimal> valores) => new(sede, Metas.Todas.Select(m =>
        new MetaResponse(m.Codigo, m.Nombre, m.Unidad, m.EsMinimo, Metas.Objetivo(m, valores), m.Limites.Select(l =>
            new LimiteResponse(l.Codigo, l.Titulo, valores[l.Codigo], Math.Max(1, l.Columna.Minimo), l.Columna.Maximo, l.Columna.Tipo == TipoDato.Entero)).ToList())).ToList());
}
