using ClosedXML.Excel;
using ISSUNNE.Api.Models;

namespace ISSUNNE.Api.Planillas;

/// <summary>Genera la planilla única: vacía para completar, o con los datos de una sede. Las dos se pueden importar.</summary>
public static class Exportador
{
    private const int FilasPreparadas = 2000;

    /// <summary>Solo salen en la exportación, para consultar. Al importar se saltean: esos datos se cargan desde la ficha.</summary>
    public static readonly string[] HojasInformativas = ["Bajas", "Derivaciones", "Gastos", "Atenciones de Salud Familiar", "Familiares afiliados"];

    private static readonly string[] Instrucciones =
    [
        "Cada hoja corresponde a un registro: UPCM usa Registro y Seguimiento, y Salud Familiar usa la suya. Si una no se usa, se deja vacía.",
        "No cambies los encabezados de la primera fila. Las columnas que no tengan datos pueden quedar vacías.",
        "En Registro UPCM y en Salud Familiar va una fila por paciente. En Seguimiento UPCM, una fila por visita.",
        "Completá siempre el DNI: con él el sistema reconoce a la persona. El ID es el número propio de cada planilla y es opcional.",
        "En Seguimiento UPCM alcanza con el DNI o el ID del paciente, la fecha y los datos de esa visita.",
        "Las fechas van como día/mes/año. La talla, en metros (por ejemplo 1,65).",
        "Los estudios de Salud Familiar se cargan en pesos, solo con el número.",
        "El IMC, las diferencias, las metas y los totales no se cargan: los calcula el sistema.",
        "Antes de guardar, el sistema muestra qué filas tienen problemas para poder corregirlas."
    ];

    public static byte[] Vacia()
    {
        using var libro = new XLWorkbook();
        var hoja = libro.AddWorksheet("Instrucciones");
        hoja.Cell(1, 1).SetValue("Cómo completar esta planilla").Style.Font.SetBold().Font.SetFontSize(14);
        for (var i = 0; i < Instrucciones.Length; i++)
            hoja.Cell(i + 3, 1).SetValue($"{i + 1}. {Instrucciones[i]}").Style.Alignment.SetWrapText();
        hoja.Column(1).Width = 100;
        foreach (var tipo in Catalogo.Hojas)
            Preparar(libro, tipo, FilasPreparadas);
        return Guardar(libro);
    }

    /// <param name="tipos">Los tipos de gasto de la sede, para poner el nombre de cada estudio o atención.</param>
    public static byte[] Exportar(IReadOnlyCollection<PacientePrograma> vinculos, IReadOnlyCollection<TipoGasto> tipos)
    {
        using var libro = new XLWorkbook();
        var upcm = vinculos.Where(v => v.Programa.Codigo == Catalogo.HojaRegistroUpcm.Programa).ToList();
        Escribir(Catalogo.HojaRegistroUpcm, upcm, (v, c) => Valor(v, v.RegistroUpcm, null, c));
        Escribir(Catalogo.HojaSeguimientoUpcm, upcm.Where(v => v.RegistroUpcm is not null).SelectMany(v => Visita.De(v.RegistroUpcm!)
                .Select(visita => (Vinculo: v, Visita: visita))).ToList(),
            (f, c) => Valor(f.Vinculo, f.Vinculo.RegistroUpcm, f.Visita, c));
        Escribir(Catalogo.HojaSaludFamiliar, vinculos.Where(v => v.Programa.Codigo == Catalogo.HojaSaludFamiliar.Programa).ToList(),
            (v, c) => Valor(v, v.RegistroSaludFamiliar, null, c));

        Informativa(HojasInformativas[0], ["Fecha de ingreso", "Fecha de la baja", "Motivo"],
            vinculos.Where(v => v.Estado == PacientePrograma.DeBaja).OrderBy(v => v.FechaEgreso)
                .Select(v => (v, new object?[] { v.FechaIngreso, v.FechaEgreso, v.Observaciones })));
        Informativa(HojasInformativas[1], ["Profesión", "Fecha del turno", "Asistió"],
            vinculos.SelectMany(v => v.Derivaciones, (v, d) => (v, d)).OrderBy(x => x.d.FechaTurno).ThenBy(x => x.d.DerivacionId)
                .Select(x => (x.v, new object?[] { x.d.Profesion, x.d.FechaTurno, x.d.Asistio })));
        var porCodigo = tipos.ToDictionary(t => (t.Programa.Codigo, t.Codigo));
        Informativa(HojasInformativas[2], ["Fecha", "Tipo", "Estudio o atención", "Importe ($)", "Observaciones"],
            vinculos.SelectMany(Ficha.GastosDe, (v, g) => (v, g, Tipo: porCodigo.GetValueOrDefault((v.Programa.Codigo, g.Categoria))))
                .OrderBy(x => x.g.Fecha ?? DateTime.MaxValue).ThenBy(x => x.v.ProgramaId).ThenBy(x => x.g.GastoId)
                .Select(x => (x.v, new object?[]
                {
                    x.g.Fecha, (x.Tipo?.Clase ?? TipoGasto.Estudio) == TipoGasto.Atencion ? "Atención" : "Estudio",
                    x.Tipo?.Nombre ?? Ficha.NombreDeGasto(x.g.Categoria), x.g.Importe, x.g.Observaciones
                })));
        var columnasSF = Catalogo.HojaAtencionSaludFamiliar.Columnas;
        Informativa(HojasInformativas[3], columnasSF.Select(c => c.Titulo).ToArray(),
            vinculos.SelectMany(v => Ficha.AtencionesSF(v.RegistroSaludFamiliar), (v, a) => (v, a.Atencion))
                .OrderBy(x => x.Atencion.FechaAtencion).ThenBy(x => x.Atencion.AtencionSFId)
                .Select(x => (x.v, columnasSF.Select(c => x.Atencion.GetType().GetProperty(c.Propiedad)!.GetValue(x.Atencion)).ToArray())));
        Informativa(HojasInformativas[4], ["Nombre completo del familiar", "DNI del familiar"],
            vinculos.SelectMany(v => v.RegistroSaludFamiliar?.Familiares ?? [], (v, f) => (v, f))
                .OrderBy(x => x.v.Paciente.Apellido).ThenBy(x => x.f.NombreCompleto)
                .Select(x => (x.v, new object?[] { x.f.NombreCompleto, x.f.DNI })));
        return Guardar(libro);

        void Informativa(string nombre, string[] titulos, IEnumerable<(PacientePrograma Vinculo, object?[] Datos)> filas)
        {
            var hoja = libro.AddWorksheet(nombre);
            string[] encabezados = ["DNI", "Apellido", "Nombre", "Programa", .. titulos];
            for (var i = 0; i < encabezados.Length; i++)
            {
                hoja.Cell(1, i + 1).Value = encabezados[i];
                hoja.Column(i + 1).Width = 18;
            }
            var f = 2;
            foreach (var (v, datos) in filas)
            {
                object?[] valores = [v.Paciente.DNI, v.Paciente.Apellido, v.Paciente.Nombre, v.Programa.Nombre, .. datos];
                for (var c = 0; c < valores.Length; c++)
                    hoja.Cell(f, c + 1).Value = Celda(valores[c]);
                f++;
            }
            foreach (var c in Enumerable.Range(1, encabezados.Length).Where(c => encabezados[c - 1].StartsWith("Fecha")))
                hoja.Column(c).Style.NumberFormat.Format = "dd/mm/yyyy";
            Encabezado(hoja, encabezados.Length);
        }

        void Escribir<T>(Hoja tipo, List<T> filas, Func<T, Columna, object?> valor)
        {
            var hoja = Preparar(libro, tipo, Math.Max(filas.Count, 1));
            var columnas = tipo.Columnas.Where(c => c.EnPlanilla).ToList();
            for (var f = 0; f < filas.Count; f++)
                for (var c = 0; c < columnas.Count; c++)
                    hoja.Cell(f + 2, c + 1).Value = Celda(valor(filas[f], columnas[c]));
        }
    }

    /// <summary>El dato de una columna. Lo usan la exportación y la ficha.</summary>
    public static object? Valor(PacientePrograma vinculo, object? registro, Visita? visita, Columna columna) =>
        columna.Destino switch
        {
            Destino.Paciente => Leer(vinculo.Paciente, columna),
            // Un paciente cargado desde la pantalla todavía no tiene registro: se usa la fecha de ingreso al programa.
            Destino.Registro => registro is not null ? Leer(registro, columna)
                : columna.Clave is "fechaIngreso" or "fechaRegistro" ? vinculo.FechaIngreso : null,
            Destino.Factor => (registro as RegistroUpcm)?.Factores.FirstOrDefault(f => f.CodigoFactor == columna.Propiedad) is { } factor
                ? (object?)factor.Presente ?? factor.Detalle : null,
            Destino.Atencion => Leer(visita?.Atencion, columna),
            Destino.Seguimiento => Leer(visita?.Seguimiento, columna),
            Destino.Gasto => Gasto((registro as RegistroSaludFamiliar)?.Gastos.Where(g => g.Categoria == columna.Propiedad).ToList() ?? []),
            _ => columna.Clave switch
            {
                "dni" => vinculo.Paciente.DNI,
                "id" => (registro as RegistroUpcm)?.IdPacienteOrigen ?? (registro as RegistroSaludFamiliar)?.NumeroPacienteOrigen,
                "nombre" => vinculo.Paciente.Nombre,
                "apellido" => vinculo.Paciente.Apellido,
                "fecha" => visita?.Fecha,
                "numero" => visita?.Numero,
                "cancelado" => visita is null ? null : visita.Cancelada,
                "derivaciones" => Juntar(visita?.Atencion?.DerivacionesOtorgadas, visita?.Seguimiento?.Derivaciones),
                "observaciones" => Juntar(visita?.Atencion?.Observaciones, visita?.Seguimiento?.Observaciones),
                _ => null
            }
        };

    /// <summary>Las dos partes de la visita pueden tener textos distintos: no se pierde ninguno.</summary>
    private static string? Juntar(string? uno, string? otro) =>
        uno is null || otro is null || Catalogo.Normalizar(uno).Contains(Catalogo.Normalizar(otro)) ? uno ?? otro : $"{uno} / {otro}";

    private static object? Leer(object? entidad, Columna columna) => entidad?.GetType().GetProperty(columna.Propiedad)!.GetValue(entidad);

    private static object? Gasto(List<GastoSaludFamiliar> gastos) =>
        gastos.Any(g => g.Importe is not null) ? gastos.Sum(g => g.Importe ?? 0) : gastos.FirstOrDefault(g => g.Observaciones is not null)?.Observaciones;

    private static XLCellValue Celda(object? valor) => valor switch
    {
        null => Blank.Value,
        bool siNo => siNo ? "Sí" : "No",
        DateTime fecha => fecha,
        short entero => entero,
        decimal numero => numero,
        _ => valor.ToString() // siempre como texto: aunque empiece con "=", Excel no lo toma como fórmula
    };

    /// <summary>Encabezados, formatos y listas desplegables.</summary>
    private static IXLWorksheet Preparar(XLWorkbook libro, Hoja tipo, int filas)
    {
        var hoja = libro.AddWorksheet(tipo.Nombre);
        var columnas = tipo.Columnas.Where(c => c.EnPlanilla).ToList();
        for (var i = 0; i < columnas.Count; i++)
        {
            var columna = columnas[i];
            hoja.Cell(1, i + 1).Value = columna.Titulo;
            hoja.Column(i + 1).Width = Math.Clamp(columna.Titulo.Length + 2, 12, 28);
            var celdas = hoja.Range(2, i + 1, filas + 1, i + 1);
            if (columna.Tipo == TipoDato.Fecha)
                celdas.Style.NumberFormat.Format = "dd/mm/yyyy";
            else if (columna.Tipo == TipoDato.Importe)
                celdas.Style.NumberFormat.Format = "#,##0.00";
            if (columna.Opciones.Length == 0) continue;
            var lista = celdas.CreateDataValidation();
            lista.List($"\"{string.Join(',', columna.Opciones)}\"", true);
            // Se puede escribir otra cosa: solo avisa.
            lista.ErrorStyle = XLErrorStyle.Warning;
        }
        Encabezado(hoja, columnas.Count);
        return hoja;
    }

    private static void Encabezado(IXLWorksheet hoja, int columnas)
    {
        hoja.Range(1, 1, 1, columnas).Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml("#1F4E78"))
            .Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        hoja.SheetView.FreezeRows(1);
    }

    private static byte[] Guardar(XLWorkbook libro)
    {
        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return memoria.ToArray();
    }
}
