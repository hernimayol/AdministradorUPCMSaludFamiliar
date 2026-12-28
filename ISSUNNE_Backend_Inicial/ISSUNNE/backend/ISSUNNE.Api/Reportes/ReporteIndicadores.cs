using System.Globalization;
using ISSUNNE.Api.DTOs;
using MigraDoc.DocumentObjectModel;
using MigraDoc.DocumentObjectModel.Tables;
using MigraDoc.Rendering;

namespace ISSUNNE.Api.Reportes;

/// <summary>Qué incluye el reporte y quién lo pidió.</summary>
/// <param name="Sedes">Código y nombre de cada sede: una sección por sede.</param>
/// <param name="Programas">UPCM, SALUD_FAMILIAR o los dos, en ese orden.</param>
/// <param name="Desde">El primer mes del período (día 1).</param>
/// <param name="Hasta">El último mes del período (día 1), incluido.</param>
/// <param name="Usuario">Quién lo generó, para el pie de página.</param>
public record OpcionesReporte(IReadOnlyList<(string Codigo, string Nombre)> Sedes, IReadOnlyList<string> Programas,
    DateOnly Desde, DateOnly Hasta, string Usuario, DateTime Emitido);

/// <summary>
/// El PDF de indicadores: por cada sede, un resumen del período, las atenciones, ingresos y bajas de cada mes, los
/// motivos de cancelación, las metas de UPCM, las derivaciones y los gastos. Solo cantidades: no tiene datos de pacientes.
/// </summary>
public static class ReporteIndicadores
{
    public const string Upcm = "UPCM";
    public const string SaludFamiliar = "SALUD_FAMILIAR";

    private static readonly CultureInfo Es = CultureInfo.GetCultureInfo("es-AR");
    private static readonly Color Gris = new(0xFF, 0xE9, 0xEC, 0xEF);
    private static readonly Color Borde = new(0xFF, 0xAD, 0xB5, 0xBD);
    private static readonly Color Texto2 = new(0xFF, 0x49, 0x50, 0x57);
    /// <summary>Ancho útil de la hoja A4 con márgenes de 2 cm.</summary>
    private const double Ancho = 17;

    public static string NombrePrograma(string codigo) => codigo == Upcm ? "UPCM" : "Salud Familiar";

    public static byte[] Generar(IndicadoresResponse datos, OpcionesReporte o)
    {
        FuentesPdf.Iniciar();
        var documento = new Document();
        documento.Info.Title = $"Indicadores de ISSUNNE - {string.Join(" y ", o.Sedes.Select(s => s.Nombre))}";
        documento.Info.Author = o.Usuario;
        documento.Info.Subject = Periodo(o.Desde, o.Hasta);
        Estilos(documento);

        foreach (var sede in o.Sedes)
            Sede(documento, Filtrar(datos, sede.Codigo, o), sede.Nombre, o);

        var renderer = new PdfDocumentRenderer { Document = documento };
        renderer.RenderDocument();
        renderer.PdfDocument.Info.Creator = "ISSUNNE";
        using var salida = new MemoryStream();
        renderer.PdfDocument.Save(salida, false);
        return salida.ToArray();
    }

    /// <summary>"Enero a diciembre de 2026", "Octubre de 2025 a marzo de 2026" o "Marzo de 2026".</summary>
    public static string Periodo(DateOnly desde, DateOnly hasta)
    {
        string Mes(DateOnly f) => f.ToString("MMMM", Es);
        if (desde == hasta) return Mayuscula($"{Mes(desde)} de {desde.Year}");
        return Mayuscula(desde.Year == hasta.Year
            ? $"{Mes(desde)} a {Mes(hasta)} de {hasta.Year}"
            : $"{Mes(desde)} de {desde.Year} a {Mes(hasta)} de {hasta.Year}");
    }

    // ---- Datos de una sede ----

    /// <summary>Lo de la sede y los programas elegidos. Los meses fuera del período, y los datos sin fecha, se cuentan aparte.</summary>
    private sealed record DatosSede(
        IReadOnlyList<AtencionesDelMes> Atenciones, IReadOnlyList<CancelacionesDelMes> Cancelaciones,
        IReadOnlyList<MovimientosDelMes> Movimientos, IReadOnlyList<DerivacionesDelMes> Derivaciones,
        IReadOnlyList<GastosDelMes> Gastos, IReadOnlyList<PacientesEnMeta> Metas, int SinFecha);

    private static DatosSede Filtrar(IndicadoresResponse d, string sede, OpcionesReporte o)
    {
        var desde = o.Desde.ToString("yyyy-MM");
        var hasta = o.Hasta.ToString("yyyy-MM");
        bool Es(string s, string programa) => s == sede && o.Programas.Contains(programa);
        bool EnPeriodo(string? mes) => mes is not null && string.CompareOrdinal(mes, desde) >= 0 && string.CompareOrdinal(mes, hasta) <= 0;

        var sinFecha = d.Atenciones.Where(a => Es(a.Sede, a.Programa) && a.Mes is null).Sum(a => a.Atendidas + a.Canceladas)
            + d.Movimientos.Where(m => Es(m.Sede, m.Programa) && m.Mes is null).Sum(m => m.Ingresos + m.Bajas)
            + d.Derivaciones.Where(x => Es(x.Sede, x.Programa) && x.Mes is null).Sum(x => x.Asistieron + x.Faltaron + x.SinDato)
            + d.Gastos.Where(g => Es(g.Sede, g.Programa) && g.Mes is null).Sum(g => g.Cantidad);
        return new DatosSede(
            [.. d.Atenciones.Where(a => Es(a.Sede, a.Programa) && EnPeriodo(a.Mes))],
            [.. d.Cancelaciones.Where(c => Es(c.Sede, c.Programa) && EnPeriodo(c.Mes))],
            [.. d.Movimientos.Where(m => Es(m.Sede, m.Programa) && EnPeriodo(m.Mes))],
            [.. d.Derivaciones.Where(x => Es(x.Sede, x.Programa) && EnPeriodo(x.Mes))],
            [.. d.Gastos.Where(g => Es(g.Sede, g.Programa) && EnPeriodo(g.Mes))],
            [.. d.Metas.Where(m => m.Sede == sede && o.Programas.Contains(Upcm))],
            sinFecha);
    }

    // ---- Armado ----

    private static void Estilos(Document documento)
    {
        var normal = documento.Styles[StyleNames.Normal]!;
        normal.Font.Name = "Arial";
        normal.Font.Size = 9;
        normal.Font.Color = Colors.Black;

        var titulo = documento.Styles[StyleNames.Heading1]!;
        titulo.Font.Size = 16;
        titulo.Font.Bold = true;
        titulo.ParagraphFormat.SpaceAfter = Unit.FromPoint(2);

        var seccion = documento.Styles[StyleNames.Heading2]!;
        seccion.Font.Size = 11.5;
        seccion.Font.Bold = true;
        seccion.ParagraphFormat.SpaceBefore = Unit.FromPoint(14);
        seccion.ParagraphFormat.SpaceAfter = Unit.FromPoint(5);
        seccion.ParagraphFormat.KeepWithNext = true;

        var nota = documento.Styles.AddStyle("Nota", StyleNames.Normal);
        nota.Font.Size = 8;
        nota.Font.Color = Texto2;
        nota.ParagraphFormat.SpaceBefore = Unit.FromPoint(3);
        nota.ParagraphFormat.KeepTogether = true;
    }

    private static void Sede(Document documento, DatosSede d, string nombreSede, OpcionesReporte o)
    {
        var seccion = documento.AddSection();
        seccion.PageSetup = documento.DefaultPageSetup.Clone();
        seccion.PageSetup.PageFormat = PageFormat.A4;
        seccion.PageSetup.TopMargin = Unit.FromCentimeter(2.6);
        seccion.PageSetup.BottomMargin = Unit.FromCentimeter(2.2);
        seccion.PageSetup.LeftMargin = seccion.PageSetup.RightMargin = Unit.FromCentimeter(2);
        seccion.PageSetup.HeaderDistance = Unit.FromCentimeter(1.1);
        seccion.PageSetup.FooterDistance = Unit.FromCentimeter(1);
        var programas = string.Join(" y ", o.Programas.Select(NombrePrograma));
        var periodo = Periodo(o.Desde, o.Hasta);

        var encabezado = seccion.Headers.Primary.AddParagraph();
        encabezado.Format.AddTabStop(Unit.FromCentimeter(Ancho), TabAlignment.Right);
        encabezado.Format.Borders.Bottom = new Border { Width = 0.5, Color = Borde };
        encabezado.Format.Font.Size = 8;
        encabezado.AddFormattedText("ISSUNNE", TextFormat.Bold);
        encabezado.AddText(" · Indicadores");
        encabezado.AddTab();
        encabezado.AddText($"Sede {nombreSede} · {programas} · {periodo}");

        var pie = seccion.Footers.Primary.AddParagraph();
        pie.Format.AddTabStop(Unit.FromCentimeter(Ancho), TabAlignment.Right);
        pie.Format.Font.Size = 7.5;
        pie.Format.Font.Color = Texto2;
        pie.AddText($"Generado por {o.Usuario} el {o.Emitido.ToString("dd/MM/yyyy", Es)} a las {o.Emitido.ToString("HH:mm", Es)}");
        pie.AddTab();
        pie.AddText("Página ");
        pie.AddPageField();
        pie.AddText(" de ");
        pie.AddNumPagesField();

        seccion.AddParagraph($"Indicadores de la sede {nombreSede}", StyleNames.Heading1);
        var subtitulo = seccion.AddParagraph($"{programas} · {periodo}");
        subtitulo.Format.Font.Size = 10.5;
        subtitulo.Format.Font.Color = Texto2;
        subtitulo.Format.SpaceAfter = Unit.FromPoint(4);
        var conUpcm = o.Programas.Contains(Upcm);
        var aclaracion = seccion.AddParagraph(
            "Solo cantidades: el reporte no tiene datos de pacientes. Las atenciones, los ingresos, las bajas, las derivaciones y los gastos son del período"
            + (conUpcm ? "; las metas, de los pacientes activos hoy." : "."),
            "Nota");
        aclaracion.Format.SpaceAfter = Unit.FromPoint(2);

        Resumen(seccion, d, o.Programas);
        PorMes(seccion, "Atenciones por mes", o, ["Atendidas", "Canceladas"],
            [.. d.Atenciones.Select(a => (a.Mes!, a.Programa, new[] { a.Atendidas, a.Canceladas }))],
            (conUpcm ? "En UPCM, la 1ª atención es la primera visita. " : "") + "Canceladas: turnos a los que el paciente no vino.");
        Cancelaciones(seccion, d, o.Programas);
        PorMes(seccion, "Ingresos y bajas por mes", o, ["Ingresos", "Bajas"],
            [.. d.Movimientos.Select(m => (m.Mes!, m.Programa, new[] { m.Ingresos, m.Bajas }))],
            "Ingresos por la fecha de ingreso al programa, también de quienes después se dieron de baja. Bajas por la fecha de la baja, solo de quienes siguen de baja.");
        if (conUpcm) MetasUpcm(seccion, d);
        Derivaciones(seccion, d);
        Gastos(seccion, d, o.Programas);

        if (d.SinFecha > 0)
            seccion.AddParagraph(
                d.SinFecha == 1
                    ? "Hay 1 dato sin fecha (una atención, un ingreso, una derivación o un gasto) que no entra en ningún período."
                    : $"Hay {N(d.SinFecha)} datos sin fecha (atenciones, ingresos, derivaciones o gastos) que no entran en ningún período.",
                "Nota");
    }

    private static void Resumen(Section seccion, DatosSede d, IReadOnlyList<string> programas)
    {
        seccion.AddParagraph("Resumen del período", StyleNames.Heading2);
        var filas = new List<string[]>();
        void Fila(string titulo, Func<string, string> valor, Func<string>? total = null) =>
            filas.Add([titulo, .. programas.Select(valor), .. programas.Count > 1 ? new[] { total!() } : []]);
        int Suma<T>(IEnumerable<T> l, string? p, Func<T, string> programa, Func<T, int> valor) =>
            l.Where(x => p is null || programa(x) == p).Sum(valor);

        Fila("Pacientes que ingresaron", p => N(Suma(d.Movimientos, p, m => m.Programa, m => m.Ingresos)),
            () => N(Suma(d.Movimientos, null, m => m.Programa, m => m.Ingresos)));
        Fila("Bajas", p => N(Suma(d.Movimientos, p, m => m.Programa, m => m.Bajas)),
            () => N(Suma(d.Movimientos, null, m => m.Programa, m => m.Bajas)));
        Fila("Atenciones", p => N(Suma(d.Atenciones, p, a => a.Programa, a => a.Atendidas)),
            () => N(Suma(d.Atenciones, null, a => a.Programa, a => a.Atendidas)));
        string Canceladas(string? p)
        {
            var canceladas = Suma(d.Atenciones, p, a => a.Programa, a => a.Canceladas);
            var turnos = canceladas + Suma(d.Atenciones, p, a => a.Programa, a => a.Atendidas);
            return turnos == 0 ? "0" : $"{N(canceladas)} ({Porcentaje(canceladas, turnos)})";
        }
        Fila("Turnos cancelados", p => Canceladas(p), () => Canceladas(null));
        Fila("Derivaciones", p => N(Suma(d.Derivaciones, p, x => x.Programa, x => x.Asistieron + x.Faltaron + x.SinDato)),
            () => N(Suma(d.Derivaciones, null, x => x.Programa, x => x.Asistieron + x.Faltaron + x.SinDato)));
        Fila("Gastos", p => Pesos(d.Gastos.Where(g => g.Programa == p).Sum(g => g.Importe)), () => Pesos(d.Gastos.Sum(g => g.Importe)));

        var resto = (Ancho - 6) / (programas.Count + (programas.Count > 1 ? 1 : 0));
        Tabla(seccion,
            [("", 6, false), .. programas.Select(p => (NombrePrograma(p), resto, true)), .. programas.Count > 1 ? new[] { ("Total", resto, true) } : []],
            filas, null);
        seccion.AddParagraph("Turnos cancelados: el porcentaje es sobre todos los turnos del período (atendidos y cancelados).", "Nota");
    }

    /// <summary>Una fila por mes del período, también los que no tienen datos, con dos columnas por programa.</summary>
    private static void PorMes(Section seccion, string titulo, OpcionesReporte o, string[] columnas,
        IReadOnlyList<(string Mes, string Programa, int[] Valores)> datos, string nota)
    {
        seccion.AddParagraph(titulo, StyleNames.Heading2);
        var meses = new List<DateOnly>();
        for (var m = o.Desde; m <= o.Hasta; m = m.AddMonths(1)) meses.Add(m);
        int Valor(string mes, string programa, int i) => datos.Where(x => x.Mes == mes && x.Programa == programa).Sum(x => x.Valores[i]);

        var porPrograma = o.Programas.Count > 1;
        var ancho = (Ancho - 4) / (o.Programas.Count * columnas.Length);
        var titulos = o.Programas.SelectMany(p => columnas.Select(c => (porPrograma ? $"{NombrePrograma(p)}: {c.ToLowerInvariant()}" : c, ancho, true)));
        var filas = meses.Select(m =>
        {
            var mes = m.ToString("yyyy-MM");
            return new[] { Mayuscula(m.ToString("MMMM yyyy", Es)) }
                .Concat(o.Programas.SelectMany(p => columnas.Select((_, i) => N(Valor(mes, p, i))))).ToArray();
        }).ToList();
        var total = new[] { "Total" }
            .Concat(o.Programas.SelectMany(p => columnas.Select((_, i) => N(datos.Where(x => x.Programa == p).Sum(x => x.Valores[i]))))).ToArray();
        Tabla(seccion, [("Mes", 4, false), .. titulos], filas, total);
        seccion.AddParagraph(nota, "Nota");
    }

    private static void Cancelaciones(Section seccion, DatosSede d, IReadOnlyList<string> programas)
    {
        seccion.AddParagraph("Motivos de los turnos cancelados", StyleNames.Heading2);
        if (d.Cancelaciones.Count == 0)
        {
            seccion.AddParagraph("No hubo turnos cancelados en el período.");
            return;
        }
        var porPrograma = programas.Count > 1;
        var tipos = d.Cancelaciones.GroupBy(c => c.Tipo).OrderByDescending(g => g.Sum(c => c.Cantidad)).ThenBy(g => g.Key, StringComparer.Ordinal);
        var resto = (Ancho - 7) / (programas.Count + (porPrograma ? 1 : 0));
        Tabla(seccion,
            [("Motivo", 7, false), .. programas.Select(p => (NombrePrograma(p), resto, true)), .. porPrograma ? new[] { ("Total", resto, true) } : []],
            [.. tipos.Select(g => new[] { g.Key }
                .Concat(programas.Select(p => N(g.Where(c => c.Programa == p).Sum(c => c.Cantidad))))
                .Concat(porPrograma ? [N(g.Sum(c => c.Cantidad))] : []).ToArray())],
            [.. new[] { "Total" }.Concat(programas.Select(p => N(d.Cancelaciones.Where(c => c.Programa == p).Sum(c => c.Cantidad))))
                .Concat(porPrograma ? [N(d.Cancelaciones.Sum(c => c.Cantidad))] : [])]);
        seccion.AddParagraph("El motivo se carga con texto libre; el sistema lo clasifica por las palabras que usa.", "Nota");
    }

    private static void MetasUpcm(Section seccion, DatosSede d)
    {
        seccion.AddParagraph("Metas de UPCM", StyleNames.Heading2);
        if (d.Metas.Count == 0)
        {
            seccion.AddParagraph("No hay pacientes activos en UPCM.");
            return;
        }
        Tabla(seccion,
            [("Meta", 4.4, false), ("Objetivo", 3.6, false), ("Cumplen", 2, true), ("No cumplen", 2.2, true), ("Sin medición", 2.4, true), ("% que cumple", 2.4, true)],
            [.. d.Metas.Select(m => new[]
            {
                m.Nombre, m.Objetivo, N(m.Cumplen), N(m.NoCumplen), N(m.SinMedicion),
                m.Cumplen + m.NoCumplen == 0 ? "—" : Porcentaje(m.Cumplen, m.Cumplen + m.NoCumplen),
            })],
            null);
        seccion.AddParagraph(
            "Pacientes activos hoy, según su última medición. El porcentaje es sobre los que tienen medición. En la HbA1c, cada paciente se compara con su meta, que puede ser propia.",
            "Nota");
    }

    private static void Derivaciones(Section seccion, DatosSede d)
    {
        seccion.AddParagraph("Derivaciones a otros profesionales", StyleNames.Heading2);
        if (d.Derivaciones.Count == 0)
        {
            seccion.AddParagraph("No hubo derivaciones con turno en el período.");
            return;
        }
        var profesiones = d.Derivaciones.GroupBy(x => x.Profesion)
            .OrderByDescending(g => g.Sum(x => x.Asistieron + x.Faltaron + x.SinDato)).ThenBy(g => g.Key, StringComparer.Ordinal);
        string[] Fila(string titulo, IEnumerable<DerivacionesDelMes> l)
        {
            var lista = l.ToList();
            var (si, no, sin) = (lista.Sum(x => x.Asistieron), lista.Sum(x => x.Faltaron), lista.Sum(x => x.SinDato));
            return [titulo, N(si), N(no), N(sin), N(si + no + sin), si + no == 0 ? "—" : Porcentaje(si, si + no)];
        }
        Tabla(seccion,
            [("Profesión", 5, false), ("Asistieron", 2.2, true), ("Faltaron", 2.2, true), ("Sin dato", 2.2, true), ("Total", 2.2, true), ("% de asistencia", 3.2, true)],
            [.. profesiones.Select(g => Fila(g.Key, g))], Fila("Total", d.Derivaciones));
        seccion.AddParagraph(
            "Por el mes del turno, de los dos programas si se eligieron ambos. Sin dato: todavía no se cargó si fue, también los turnos que no llegaron. La asistencia es sobre los que tienen el dato.",
            "Nota");
    }

    private static void Gastos(Section seccion, DatosSede d, IReadOnlyList<string> programas)
    {
        seccion.AddParagraph("Gastos en estudios y atenciones", StyleNames.Heading2);
        if (d.Gastos.Count == 0)
        {
            seccion.AddParagraph("No hubo gastos en el período.");
            return;
        }
        var filas = new List<string[]>();
        var negritas = new HashSet<int>();
        foreach (var programa in programas)
        {
            var delPrograma = d.Gastos.Where(g => g.Programa == programa).ToList();
            if (delPrograma.Count == 0) continue;
            if (programas.Count > 1)
            {
                negritas.Add(filas.Count);
                filas.Add([NombrePrograma(programa), "", "", ""]);
            }
            foreach (var clase in delPrograma.GroupBy(g => g.Clase).OrderByDescending(g => g.Key, StringComparer.Ordinal))
            {
                // Los nombres se dejan en el orden en que vienen: el de los tipos de gasto de la sede.
                foreach (var estudio in clase.GroupBy(g => g.Estudio))
                    filas.Add([$"{(clase.Key == "ESTUDIO" ? "Estudio" : "Atención")}: {estudio.Key}", N(estudio.Sum(g => g.Cantidad)),
                        N(estudio.Sum(g => g.SinImporte)), Pesos(estudio.Sum(g => g.Importe))]);
            }
            if (programas.Count > 1)
            {
                negritas.Add(filas.Count);
                filas.Add([$"Subtotal de {NombrePrograma(programa)}", N(delPrograma.Sum(g => g.Cantidad)),
                    N(delPrograma.Sum(g => g.SinImporte)), Pesos(delPrograma.Sum(g => g.Importe))]);
            }
        }
        var tabla = Tabla(seccion, [("Estudio o atención", 8.5, false), ("Cantidad", 2.4, true), ("Sin importe", 2.4, true), ("Importe", 3.7, true)],
            filas, ["Total", N(d.Gastos.Sum(g => g.Cantidad)), N(d.Gastos.Sum(g => g.SinImporte)), Pesos(d.Gastos.Sum(g => g.Importe))]);
        foreach (var i in negritas) tabla.Rows[i + 1].Format.Font.Bold = true;

        var delRegistro = d.Gastos.Where(g => g.MesDelRegistro).Sum(g => g.Cantidad);
        var nota = "Sin importe: gastos que todavía no tienen un importe cargado (por ejemplo, en proceso); no suman en pesos.";
        if (delRegistro > 0)
            nota += delRegistro == 1
                ? " Incluye 1 gasto importado sin fecha, contado en el mes en que se registró el paciente."
                : $" Incluye {N(delRegistro)} gastos importados sin fecha, contados en el mes en que se registró el paciente.";
        seccion.AddParagraph(nota, "Nota");
    }

    /// <summary>Una tabla con encabezado gris que se repite en cada página, y una fila de total en negrita.</summary>
    private static Table Tabla(Section seccion, IReadOnlyList<(string Titulo, double Ancho, bool Numero)> columnas,
        IReadOnlyList<string[]> filas, string[]? total)
    {
        var tabla = seccion.AddTable();
        tabla.Borders.Width = 0.4;
        tabla.Borders.Color = Borde;
        tabla.Borders.Left.Visible = tabla.Borders.Right.Visible = false;
        tabla.TopPadding = tabla.BottomPadding = Unit.FromPoint(2.5);
        tabla.LeftPadding = tabla.RightPadding = Unit.FromPoint(4);
        foreach (var c in columnas)
        {
            var columna = tabla.AddColumn(Unit.FromCentimeter(c.Ancho));
            columna.Format.Alignment = c.Numero ? ParagraphAlignment.Right : ParagraphAlignment.Left;
        }
        var titulos = tabla.AddRow();
        titulos.HeadingFormat = true;
        titulos.Shading.Color = Gris;
        titulos.Format.Font.Bold = true;
        titulos.VerticalAlignment = VerticalAlignment.Bottom;
        for (var i = 0; i < columnas.Count; i++) titulos.Cells[i].AddParagraph(columnas[i].Titulo);

        foreach (var fila in filas.Concat(total is null ? [] : [total]))
        {
            var r = tabla.AddRow();
            for (var i = 0; i < fila.Length; i++) r.Cells[i].AddParagraph(fila[i]);
        }
        if (total is not null)
        {
            var ultima = tabla.Rows[tabla.Rows.Count - 1];
            ultima.Format.Font.Bold = true;
            ultima.Borders.Top.Width = 0.9;
            ultima.Borders.Top.Color = Colors.Black;
        }
        // Una tabla corta no se parte entre dos páginas; en una larga, el total no queda solo en la siguiente.
        if (tabla.Rows.Count <= 25) titulos.KeepWith = tabla.Rows.Count - 1;
        else tabla.Rows[tabla.Rows.Count - 3].KeepWith = 2;
        return tabla;
    }

    private static string N(int n) => n.ToString("N0", Es);
    private static string Pesos(decimal importe) => "$ " + importe.ToString("N2", Es);
    private static string Porcentaje(int parte, int todo) => (100.0 * parte / todo).ToString("0.#", Es) + " %";
    private static string Mayuscula(string s) => s.Length == 0 ? s : char.ToUpper(s[0], Es) + s[1..];
}
