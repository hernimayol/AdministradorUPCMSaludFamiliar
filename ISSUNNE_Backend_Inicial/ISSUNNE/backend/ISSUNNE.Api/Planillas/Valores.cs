using System.Globalization;
using System.Text.RegularExpressions;

namespace ISSUNNE.Api.Planillas;

/// <summary>Convierte el texto de las celdas. Devuelve el valor (null: sin dato) o un error para mostrar al usuario.</summary>
public static partial class Valores
{
    private static readonly HashSet<string> SinDato = ["", "sindato", "sindatos", "sd", "na", "otrosindato"];

    /// <summary>Quita espacios de más. Null si la celda no dice nada ("Sin dato", "-").</summary>
    public static string? Limpiar(string? texto)
    {
        if (texto is null) return null;
        var limpio = Espacios().Replace(texto, " ").Trim();
        return SinDato.Contains(Catalogo.Normalizar(limpio)) ? null : limpio;
    }

    public static (bool? Valor, string? Error) SiNo(string? texto) => Catalogo.Normalizar(texto ?? "") switch
    {
        "" => (null, null),
        "si" or "s" or "x" or "true" => (true, null),
        "no" or "n" or "false" => (false, null),
        _ => (null, "tiene que ser Sí o No")
    };

    public static string Respuesta(string texto)
    {
        if (SiNo(texto).Valor is { } siNo) return siNo ? "Sí" : "No";
        return Catalogo.Normalizar(texto) switch
        {
            "aunsinrealizar" or "sinasignar" or "sinrealizar" or "pendiente" => "Pendiente",
            "sinderivacionasignada" or "sinderivacion" => "Sin derivación",
            "soloasistioanutricioneneldia" or "solonutricion" => "Solo Nutrición",
            "soloasistioapsicologiaeneldia" or "solopsicologia" => "Solo Psicología",
            _ => texto
        };
    }

    public static string Sexo(string texto) => Catalogo.Normalizar(texto) switch
    {
        "f" or "femenino" or "mujer" => "Femenino",
        "m" or "masculino" or "varon" or "hombre" => "Masculino",
        "x" or "otro" or "otra" or "nobinario" => "X",
        _ => texto
    };

    /// <summary>Acepta coma o punto decimal. "12.500" es doce mil quinientos solo si la columna es un importe.</summary>
    public static (decimal? Valor, string? Error) Numero(string? texto, Columna columna)
    {
        if (texto is null) return (null, null);
        var limpio = texto.Replace("$", "").Replace("%", "").Replace(" ", "");
        if (columna.Tipo == TipoDato.Importe && Miles().IsMatch(limpio))
            limpio = limpio.Replace(".", "");
        if (limpio.Contains(','))
            limpio = limpio.Replace(".", "").Replace(',', '.');
        if (!decimal.TryParse(limpio, NumberStyles.AllowDecimalPoint | NumberStyles.AllowLeadingSign,
                CultureInfo.InvariantCulture, out var valor))
            return (null, "tiene que ser un número");

        if (columna.Clave == "adherencia" && valor is > 0 and <= 1 && !texto.Contains('%'))
            valor *= 100; // en Excel, 80 % se guarda como 0,8
        else if (columna.Clave == "talla" && valor is >= 50 and <= 250)
            valor /= 100; // está en centímetros

        // La HbA1c es un porcentaje. No se adivina qué es: cargarla mal cambiaría si el paciente está en meta.
        if (columna.Clave == "hba1c" && valor >= 50)
            return (null, "el valor parece una glucemia (mg/dL) y no una HbA1c (%)");
        if (valor < columna.Minimo || valor > columna.Maximo)
            return (null, $"tiene que estar entre {Mostrar(columna.Minimo)} y {Mostrar(columna.Maximo)}");
        if (columna.Tipo == TipoDato.Entero && valor != decimal.Truncate(valor))
            return (null, "tiene que ser un número entero");
        return (decimal.Round(valor, 2, MidpointRounding.AwayFromZero), null);
    }

    public static (DateTime? Valor, string? Error) Fecha(string? texto, bool futura)
    {
        if (texto is null) return (null, null);
        DateTime fecha;
        // Una fecha sin formato en Excel es la cantidad de días desde 1900.
        if (double.TryParse(texto, NumberStyles.AllowDecimalPoint, CultureInfo.InvariantCulture, out var dias) && dias is >= 1 and < 100000)
            fecha = DateTime.FromOADate(dias).Date;
        else if (!DateTime.TryParseExact(texto, ["yyyy-MM-dd", "d/M/yyyy", "d-M-yyyy", "d.M.yyyy", "d/M/yy", "d-M-yy"],
                     CultureInfo.InvariantCulture, DateTimeStyles.None, out fecha))
            return (null, "no es una fecha válida (día/mes/año)");

        if (fecha.Year < 1900 || fecha > DateTime.Today.AddYears(5))
            return (null, "tiene un año incorrecto");
        if (!futura && fecha > DateTime.Today)
            return (null, "es posterior a hoy");
        return (fecha, null);
    }

    public static (string? Valor, string? Error) Dni(string? texto)
    {
        if (texto is null) return (null, null);
        var digitos = texto.Replace(".", "").Replace(" ", "");
        return digitos.Length is 7 or 8 && digitos.All(char.IsAsciiDigit)
            ? (digitos, null)
            : (null, "tiene que tener 7 u 8 números");
    }

    /// <summary>"Pérez, Ana" o "Ana María Pérez". Sin coma, la última palabra se toma como apellido: hay que revisarlo.</summary>
    public static (string Nombre, string? Apellido) Separar(string completo)
    {
        var coma = completo.IndexOf(',');
        if (coma > 0 && coma < completo.Length - 1)
            return (completo[(coma + 1)..].Trim(), completo[..coma].Trim());
        var espacio = completo.LastIndexOf(' ');
        return espacio < 0 ? (completo, null) : (completo[..espacio], completo[(espacio + 1)..]);
    }

    /// <summary>
    /// Si los dos nombres pueden ser de la misma persona: comparten al menos dos palabras, o son iguales.
    /// No importan el orden, los acentos ni que falte un segundo nombre.
    /// </summary>
    public static bool MismoNombre(string uno, string otro)
    {
        var a = Palabras(uno);
        var b = Palabras(otro);
        return a.SetEquals(b) || a.Intersect(b).Count() >= 2;
    }

    private static HashSet<string> Palabras(string nombre) =>
        nombre.Split([' ', ',', '-', '.'], StringSplitOptions.RemoveEmptyEntries)
            .Select(Catalogo.Normalizar).Where(p => p is not ("" or "de" or "del" or "la" or "las" or "los")).ToHashSet();

    /// <summary>"1.250,5".</summary>
    public static string Mostrar(decimal valor) => valor.ToString("#,0.##", CultureInfo.GetCultureInfo("es-AR"));

    [GeneratedRegex(@"\s+")] private static partial Regex Espacios();
    [GeneratedRegex(@"^\d{1,3}(\.\d{3})+$")] private static partial Regex Miles();
}
