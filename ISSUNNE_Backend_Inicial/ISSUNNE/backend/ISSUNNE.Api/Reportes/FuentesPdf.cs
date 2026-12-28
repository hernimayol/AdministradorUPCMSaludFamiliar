using PdfSharp.Fonts;

namespace ISSUNNE.Api.Reportes;

/// <summary>
/// Las fuentes de los PDF, tomadas del sistema: Arial en Windows; en Linux, Liberation Sans (mide igual que Arial) o
/// DejaVu Sans. Cualquier familia que pida el documento usa esta. Si no hay ninguna, el error dice qué instalar.
/// </summary>
public sealed class FuentesPdf : IFontResolver
{
    private static readonly object Bloqueo = new();
    private static bool _iniciado;

    /// <summary>Normal, negrita, cursiva y negrita cursiva de cada familia; la primera que exista.</summary>
    private static readonly string[][] Candidatas =
    [
        [.. new[] { "arial.ttf", "arialbd.ttf", "ariali.ttf", "arialbi.ttf" }.Select(f => Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.Fonts), f))],
        [.. new[] { "Regular", "Bold", "Italic", "BoldItalic" }.Select(f => $"/usr/share/fonts/truetype/liberation/LiberationSans-{f}.ttf")],
        [.. new[] { "Regular", "Bold", "Italic", "BoldItalic" }.Select(f => $"/usr/share/fonts/liberation-sans/LiberationSans-{f}.ttf")],
        [.. new[] { "", "-Bold", "-Oblique", "-BoldOblique" }.Select(f => $"/usr/share/fonts/truetype/dejavu/DejaVuSans{f}.ttf")],
    ];

    private readonly string[] _archivos;
    private readonly Dictionary<string, byte[]> _leidas = [];

    private FuentesPdf(string[] archivos) => _archivos = archivos;

    /// <summary>Se llama antes de cada PDF; solo la primera vez hace algo, porque PDFsharp acepta una sola.</summary>
    public static void Iniciar()
    {
        lock (Bloqueo)
        {
            if (_iniciado) return;
            var archivos = Candidatas.FirstOrDefault(c => File.Exists(c[0]) && File.Exists(c[1]))
                ?? throw new InvalidOperationException(
                    "No se encontró una fuente para los PDF. En Windows hace falta Arial; en Linux, instalar fonts-liberation o fonts-dejavu.");
            GlobalFontSettings.FontResolver = new FuentesPdf(archivos);
            _iniciado = true;
        }
    }

    public FontResolverInfo ResolveTypeface(string familyName, bool bold, bool italic)
    {
        var indice = (bold ? 1 : 0) + (italic ? 2 : 0);
        // Si falta la cursiva, se inclina la normal o la negrita.
        return File.Exists(_archivos[indice])
            ? new FontResolverInfo(indice.ToString())
            : new FontResolverInfo((bold ? 1 : 0).ToString(), false, italic);
    }

    public byte[] GetFont(string faceName)
    {
        lock (_leidas)
        {
            if (!_leidas.TryGetValue(faceName, out var datos))
                _leidas[faceName] = datos = File.ReadAllBytes(_archivos[int.Parse(faceName)]);
            return datos;
        }
    }
}
