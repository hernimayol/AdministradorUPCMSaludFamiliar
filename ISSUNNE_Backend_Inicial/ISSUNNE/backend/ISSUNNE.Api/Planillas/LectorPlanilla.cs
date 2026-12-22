using System.Globalization;
using System.IO.Compression;
using ClosedXML.Excel;

namespace ISSUNNE.Api.Planillas;

/// <summary>El archivo no se puede importar. El mensaje es para el usuario.</summary>
public sealed class PlanillaInvalidaException(string mensaje) : Exception(mensaje);

public sealed record FilaLeida(Hoja Hoja, string NombreHoja, int Numero, Dictionary<string, string> Valores);
public sealed record HojaLeida(string Nombre, TipoHoja Tipo, int Filas, IReadOnlyList<string> ColumnasIgnoradas);
public sealed record HojaIgnorada(string Nombre, string Motivo);
public sealed record Lectura(List<FilaLeida> Filas, List<HojaLeida> Hojas, List<HojaIgnorada> Ignoradas);

/// <summary>Lee un .xlsx: reconoce las hojas por sus encabezados y devuelve el texto de las celdas, sin interpretarlo.</summary>
public static class LectorPlanilla
{
    private const long MaximoDescomprimido = 200 * 1024 * 1024;
    private const int MaximoFilas = 5000;
    /// <summary>Algunas hojas tienen un título e instrucciones antes de los encabezados.</summary>
    private const int FilasConEncabezado = 10;

    public static Lectura Leer(Stream archivo)
    {
        using var libro = Abrir(archivo);
        var resultado = new Lectura([], [], []);
        foreach (var hoja in libro.Worksheets)
            LeerHoja(hoja, resultado);
        if (resultado.Hojas.Count == 0)
            throw new PlanillaInvalidaException(
                "El archivo no tiene ninguna hoja con las columnas esperadas. Podés descargar la planilla vacía y copiar ahí los datos.");
        if (resultado.Filas.Count == 0)
            throw new PlanillaInvalidaException("El archivo no tiene filas con datos.");
        return resultado;
    }

    private static XLWorkbook Abrir(Stream archivo)
    {
        try
        {
            // Un .xlsx es un zip: uno chico puede ocupar muchísimo al abrirlo.
            using (var zip = new ZipArchive(archivo, ZipArchiveMode.Read, leaveOpen: true))
                if (zip.Entries.Sum(e => e.Length) > MaximoDescomprimido)
                    throw new PlanillaInvalidaException("El archivo es demasiado grande.");
            archivo.Position = 0;
            return new XLWorkbook(archivo);
        }
        catch (Exception ex) when (ex is not (PlanillaInvalidaException or OutOfMemoryException))
        {
            throw new PlanillaInvalidaException("No se pudo leer el archivo. Tiene que ser un Excel (.xlsx) sin contraseña.");
        }
    }

    private static void LeerHoja(IXLWorksheet hoja, Lectura resultado)
    {
        if (Exportador.HojasInformativas.Contains(hoja.Name.Trim(), StringComparer.OrdinalIgnoreCase))
        {
            resultado.Ignoradas.Add(new HojaIgnorada(hoja.Name, "Es solo para consultar: las bajas, las derivaciones y los gastos se cargan desde la ficha."));
            return;
        }
        var ultima = hoja.LastRowUsed(XLCellsUsedOptions.Contents)?.RowNumber() ?? 0;
        for (var fila = 1; fila <= Math.Min(ultima, FilasConEncabezado); fila++)
        {
            var encabezados = hoja.Row(fila).CellsUsed(XLCellsUsedOptions.Contents)
                .Select(c => (Posicion: c.Address.ColumnNumber, Texto: Texto(c)?.Trim() ?? ""))
                .Where(e => e.Texto != "").ToList();
            if (Catalogo.Reconocer(encabezados.Select(e => e.Texto).ToList()) is { } tipo)
            {
                LeerFilas(hoja, tipo, fila + 1, ultima, encabezados, resultado);
                return;
            }
        }
        if (ultima > 0)
            resultado.Ignoradas.Add(new HojaIgnorada(hoja.Name, "No tiene las columnas esperadas."));
    }

    private static void LeerFilas(IXLWorksheet hoja, Hoja tipo, int desde, int ultima,
        List<(int Posicion, string Texto)> encabezados, Lectura resultado)
    {
        var columnas = new Dictionary<string, int>();
        var ignoradas = new List<string>();
        foreach (var (posicion, texto) in encabezados)
        {
            var columna = tipo.PorEncabezado(texto);
            // Si un encabezado está repetido, vale el primero.
            if (columna is null ? !Catalogo.EsCalculada(texto) : !columnas.TryAdd(columna.Clave, posicion))
                ignoradas.Add(texto);
        }

        var filas = new List<FilaLeida>();
        for (var numero = desde; numero <= ultima; numero++)
        {
            var valores = new Dictionary<string, string>();
            foreach (var (clave, posicion) in columnas)
                if (Texto(hoja.Cell(numero, posicion)) is { } texto && !string.IsNullOrWhiteSpace(texto))
                    valores[clave] = texto;
            if (TieneDatos(tipo, valores))
                filas.Add(new FilaLeida(tipo, hoja.Name, numero, valores));
            if (filas.Count > MaximoFilas)
                throw new PlanillaInvalidaException($"La hoja {hoja.Name} tiene más de {MaximoFilas} filas. Dividila en varios archivos.");
        }
        resultado.Filas.AddRange(filas);
        resultado.Hojas.Add(new HojaLeida(hoja.Name, tipo.Tipo, filas.Count, ignoradas));
    }

    /// <summary>
    /// Descarta las filas preparadas para completar: las que solo tienen un valor ya puesto (la obra social, por ejemplo)
    /// y, en el seguimiento, las que solo identifican al paciente.
    /// </summary>
    private static bool TieneDatos(Hoja hoja, Dictionary<string, string> valores)
    {
        var otros = valores.Keys.Count(clave => clave is not ("dni" or "id" or "nombre" or "apellido" or "nombreCompleto"));
        var identificado = otros < valores.Count;
        return hoja.Tipo == TipoHoja.SeguimientoUpcm ? otros > 1 || (identificado && otros > 0) : otros > 1 || identificado;
    }

    private static string? Texto(IXLCell celda)
    {
        // En las fórmulas se usa el último resultado que guardó Excel, sin volver a calcular.
        var valor = celda.HasFormula ? celda.CachedValue : celda.Value;
        if (valor.IsBlank || valor.IsError) return null;
        if (valor.IsDateTime) return valor.GetDateTime().ToString("yyyy-MM-dd", CultureInfo.InvariantCulture);
        if (valor.IsNumber)
        {
            var numero = valor.GetNumber();
            return Math.Abs(numero) < 1e15
                ? ((decimal)numero).ToString("0.##########", CultureInfo.InvariantCulture)
                : numero.ToString("R", CultureInfo.InvariantCulture);
        }
        if (valor.IsBoolean) return valor.GetBoolean() ? "Sí" : "No";
        return valor.ToString(CultureInfo.InvariantCulture);
    }
}
