using ClosedXML.Excel;
using ISSUNNE.Api.Models;

namespace ISSUNNE.Api.Planillas;

/// <summary>Genera la planilla única: vacía para completar, o con los datos de una sede. Las dos se pueden importar.</summary>
public static class Exportador
{
    private const int FilasPreparadas = 2000;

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

    public static byte[] Exportar(IReadOnlyCollection<PacientePrograma> vinculos)
    {
        using var libro = new XLWorkbook();
        var upcm = vinculos.Where(v => v.Programa.Codigo == Catalogo.HojaRegistroUpcm.Programa).ToList();
        Escribir(Catalogo.HojaRegistroUpcm, upcm, (v, c) => Valor(v, v.RegistroUpcm, null, null, c));
        Escribir(Catalogo.HojaSeguimientoUpcm, upcm.Where(v => v.RegistroUpcm is not null).SelectMany(v => Visitas(v.RegistroUpcm!)
                .Select(visita => (Vinculo: v, visita.Atencion, visita.Seguimiento))).ToList(),
            (f, c) => Valor(f.Vinculo, f.Vinculo.RegistroUpcm, f.Atencion, f.Seguimiento, c));
        Escribir(Catalogo.HojaSaludFamiliar, vinculos.Where(v => v.Programa.Codigo == Catalogo.HojaSaludFamiliar.Programa).ToList(),
            (v, c) => Valor(v, v.RegistroSaludFamiliar, null, null, c));
        return Guardar(libro);

        void Escribir<T>(Hoja tipo, List<T> filas, Func<T, Columna, object?> valor)
        {
            var hoja = Preparar(libro, tipo, Math.Max(filas.Count, 1));
            var columnas = tipo.Columnas.Where(c => c.EnPlanilla).ToList();
            for (var f = 0; f < filas.Count; f++)
                for (var c = 0; c < columnas.Count; c++)
                    hoja.Cell(f + 2, c + 1).Value = Celda(valor(filas[f], columnas[c]));
        }
    }

    /// <summary>Junta la asistencia y las mediciones de la misma visita en una sola fila.</summary>
    private static IEnumerable<(AtencionUpcm? Atencion, SeguimientoUpcm? Seguimiento)> Visitas(RegistroUpcm registro)
    {
        var sueltos = registro.Seguimientos.ToList();
        var visitas = new List<(AtencionUpcm? Atencion, SeguimientoUpcm? Seguimiento)>();
        foreach (var atencion in registro.Atenciones)
        {
            var seguimiento = sueltos.FirstOrDefault(s => s.FechaControl == atencion.FechaAtencion &&
                (s.NumeroControl is null || atencion.NumeroAtencion is null || s.NumeroControl == atencion.NumeroAtencion));
            if (seguimiento is not null) sueltos.Remove(seguimiento);
            visitas.Add((atencion, seguimiento));
        }
        return visitas.Concat(sueltos.Select(s => ((AtencionUpcm?)null, (SeguimientoUpcm?)s)))
            .OrderBy(v => v.Item1?.FechaAtencion ?? v.Item2?.FechaControl);
    }

    private static object? Valor(PacientePrograma vinculo, object? registro, AtencionUpcm? atencion, SeguimientoUpcm? seguimiento, Columna columna) =>
        columna.Destino switch
        {
            Destino.Paciente => Leer(vinculo.Paciente, columna),
            // Un paciente cargado desde la pantalla todavía no tiene registro: se usa la fecha de ingreso al programa.
            Destino.Registro => registro is not null ? Leer(registro, columna)
                : columna.Clave is "fechaIngreso" or "fechaRegistro" ? vinculo.FechaIngreso : null,
            Destino.Factor => (registro as RegistroUpcm)?.Factores.FirstOrDefault(f => f.CodigoFactor == columna.Propiedad) is { } factor
                ? (object?)factor.Presente ?? factor.Detalle : null,
            Destino.Atencion => Leer(atencion, columna),
            Destino.Seguimiento => Leer(seguimiento, columna),
            Destino.Gasto => Gasto((registro as RegistroSaludFamiliar)?.Gastos.Where(g => g.Categoria == columna.Propiedad).ToList() ?? []),
            _ => columna.Clave switch
            {
                "dni" => vinculo.Paciente.DNI,
                "id" => (registro as RegistroUpcm)?.IdPacienteOrigen ?? (registro as RegistroSaludFamiliar)?.NumeroPacienteOrigen,
                "nombre" => vinculo.Paciente.Nombre,
                "apellido" => vinculo.Paciente.Apellido,
                "fecha" => atencion?.FechaAtencion ?? seguimiento?.FechaControl,
                "numero" => atencion?.NumeroAtencion ?? seguimiento?.NumeroControl,
                "derivaciones" => atencion?.DerivacionesOtorgadas ?? seguimiento?.Derivaciones,
                "observaciones" => atencion?.Observaciones ?? seguimiento?.Observaciones,
                _ => null
            }
        };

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
        var encabezado = hoja.Range(1, 1, 1, columnas.Count);
        encabezado.Style.Font.SetBold().Font.SetFontColor(XLColor.White).Fill.SetBackgroundColor(XLColor.FromHtml("#1F4E78"))
            .Alignment.SetWrapText().Alignment.SetVertical(XLAlignmentVerticalValues.Center);
        hoja.SheetView.FreezeRows(1);
        return hoja;
    }

    private static byte[] Guardar(XLWorkbook libro)
    {
        using var memoria = new MemoryStream();
        libro.SaveAs(memoria);
        return memoria.ToArray();
    }
}
