using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;

namespace ISSUNNE.Api.Planillas;

/// <summary>Un valor que se puede cambiar.</summary>
/// <param name="Codigo">El de la tabla MetasUPCM.</param>
/// <param name="Clave">Columna de la hoja de seguimiento, que define entre qué valores puede estar.</param>
/// <param name="AlIngreso">Null si no se mide al ingresar.</param>
public sealed record Limite(string Codigo, string Titulo, string Clave,
    Func<SeguimientoUpcm, decimal?> EnControl, Func<RegistroUpcm, decimal?>? AlIngreso = null)
{
    public Columna Columna => Catalogo.HojaSeguimientoUpcm.PorClave(Clave)!;
}

/// <param name="EsMinimo">True: hay que llegar al valor. False: hay que estar por debajo.</param>
/// <param name="Limites">Más de uno si se miden juntos, como la presión: se cumple solo si se cumplen todos.</param>
public sealed record Meta(string Codigo, string Nombre, string Unidad, bool EsMinimo, params Limite[] Limites);

/// <summary>
/// Las metas de UPCM. Cada sede tiene sus valores, que están en la base y los cambian sus administradores.
/// Se comparan con la última medición de cada paciente. Para agregar una se suma acá y en un script.
/// </summary>
public static class Metas
{
    // La HbA1c solo se acepta entre 3 y 25 %: una glucemia en mg/dL no puede entrar como HbA1c y dar mal la meta.
    public static readonly IReadOnlyList<Meta> Todas =
    [
        new("PRESION", "Presión arterial", "mmHg", false,
            new("PAS", "Presión sistólica (PAS)", "pas", s => s.PAS, r => r.PASInicial),
            new("PAD", "Presión diastólica (PAD)", "pad", s => s.PAD, r => r.PADInicial)),
        new(HbA1c, "HbA1c", "%", false, new Limite(HbA1c, "HbA1c", "hba1c", s => s.HbA1c, r => r.HbA1cInicial)),
        new("LDL", "LDL", "mg/dL", false, new Limite("LDL", "LDL", "ldl", s => s.LDL, r => r.LDLInicial)),
        new("TG", "Triglicéridos", "mg/dL", false, new Limite("TG", "Triglicéridos", "tg", s => s.Trigliceridos, r => r.TrigliceridosIniciales)),
        new("ACTIVIDAD", "Actividad física", "min por semana", true,
            new Limite("ACTIVIDAD", "Actividad física", "actividad", s => s.ActividadFisicaMinSemana)),
        new("ADHERENCIA", "Adherencia", "%", true, new Limite("ADHERENCIA", "Adherencia", "adherencia", s => s.AdherenciaPorcentaje))
    ];

    /// <summary>"menor a 130/80 mmHg" o "al menos 150 min por semana".</summary>
    public static string Objetivo(Meta meta, IReadOnlyDictionary<string, decimal> valores) =>
        $"{(meta.EsMinimo ? "al menos" : "menor a")} {Texto(meta.Limites.Select(l => valores[l.Codigo]))} {meta.Unidad}";

    public const string HbA1c = "HBA1C";

    /// <summary>Los de la sede, con la meta de HbA1c propia del paciente en lugar de la de la sede si tiene.</summary>
    public static IReadOnlyDictionary<string, decimal> DelPaciente(RegistroUpcm? registro, IReadOnlyDictionary<string, decimal> deLaSede) =>
        registro?.MetaHbA1c is not { } propia ? deLaSede : new Dictionary<string, decimal>(deLaSede) { [HbA1c] = propia };

    /// <summary>
    /// Una respuesta por meta. Si el paciente no tiene esa medición, Cumple es null. La HbA1c se compara con su meta
    /// propia si tiene.
    /// </summary>
    public static List<MetaPacienteResponse> Evaluar(RegistroUpcm? registro, IReadOnlyDictionary<string, decimal> deLaSede)
    {
        var valores = DelPaciente(registro, deLaSede);
        // De la más nueva a la más vieja. Un control sin fecha va último, porque no se sabe si es el más reciente.
        var controles = registro?.Seguimientos.OrderByDescending(s => s.FechaControl)
            .ThenByDescending(s => s.NumeroControl).ThenByDescending(s => s.SeguimientoUPCMId).ToList() ?? [];
        return Todas.Select(meta =>
        {
            var objetivo = Objetivo(meta, valores);
            var propia = meta.Codigo == HbA1c && registro?.MetaHbA1c is not null;
            foreach (var control in controles)
                if (Medir(meta, l => l.EnControl(control)) is { } medidos)
                    return Comparar(medidos, control.FechaControl, false);
            return registro is not null && Medir(meta, l => l.AlIngreso?.Invoke(registro)) is { } iniciales
                ? Comparar(iniciales, registro.FechaIngreso, true)
                : new MetaPacienteResponse(meta.Codigo, meta.Nombre, objetivo, null, null, false, null, propia);

            MetaPacienteResponse Comparar(List<decimal> medidos, DateTime? fecha, bool alIngreso) => new(meta.Codigo, meta.Nombre, objetivo,
                $"{Texto(medidos)} {meta.Unidad}", fecha, alIngreso, meta.Limites.Zip(medidos)
                    .All(x => meta.EsMinimo ? x.Second >= valores[x.First.Codigo] : x.Second < valores[x.First.Codigo]), propia);
        }).ToList();
    }

    /// <summary>Null si falta alguno: con un solo valor de presión no se puede decir si está en meta.</summary>
    private static List<decimal>? Medir(Meta meta, Func<Limite, decimal?> leer)
    {
        var medidos = meta.Limites.Select(leer).OfType<decimal>().ToList();
        return medidos.Count == meta.Limites.Length ? medidos : null;
    }

    private static string Texto(IEnumerable<decimal> valores) => string.Join('/', valores.Select(Valores.Mostrar));
}
