namespace ISSUNNE.Api.Planillas;

/// <summary>
/// Agrupa los motivos de cancelación, que se escriben con texto libre. Busca palabras que empiecen con alguna de la
/// lista y usa el primer tipo que coincida: para reconocer más motivos alcanza con sumar palabras.
/// </summary>
public static class MotivoCancelacion
{
    public const string Otro = "Otro motivo";
    public const string SinMotivo = "Sin motivo cargado";

    private static readonly (string Tipo, string[] Palabras)[] Tipos =
    [
        ("Clima", ["lluvia", "llov", "tormenta", "clima", "inund"]),
        ("Salud", ["enferm", "salud", "internad", "internac", "dolor", "fiebre", "operac", "operad", "cirugia", "gripe", "descompu"]),
        ("Trabajo o estudio", ["trabaj", "labor", "facultad", "clase", "examen", "universidad", "reunion"]),
        ("Viaje o traslado", ["viaj", "lejos", "distancia", "transporte", "colectivo", "traslad"]),
        ("Familia o tema personal", ["famili", "hijo", "hija", "madre", "padre", "personal", "duelo", "falleci"]),
        ("Falta de tiempo", ["tiempo", "horario", "ocupad"]),
        ("Olvido o sin aviso", ["olvid", "aviso", "avisar", "contest", "respond", "comunic"]),
        ("Suspendido por el centro", ["feriado", "paro", "suspend", "profesional", "asueto"])
    ];

    public static string Clasificar(string? motivo)
    {
        if (Valores.Limpiar(motivo) is not { } texto) return SinMotivo;
        var palabras = texto.Split([' ', ',', '.', ';', ':', '/', '-', '(', ')'], StringSplitOptions.RemoveEmptyEntries)
            .Select(Catalogo.Normalizar).ToList();
        // "Mal tiempo" es el clima, no la falta de tiempo.
        if (Catalogo.Normalizar(texto).Contains("maltiempo")) return "Clima";
        return Tipos.FirstOrDefault(t => palabras.Any(p => t.Palabras.Any(p.StartsWith))).Tipo ?? Otro;
    }
}
