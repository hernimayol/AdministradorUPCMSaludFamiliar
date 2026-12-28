using System.Globalization;
using System.Text;
using ISSUNNE.Api.Models;

namespace ISSUNNE.Api.Planillas;

/// <summary>
/// Las columnas de la planilla única (docs/cambios/docs-planilla_unica.md). Con esta lista se leen los archivos,
/// se exportan los datos y se genera la planilla vacía: para agregar una columna alcanza con sumarla acá.
/// </summary>
public static class Catalogo
{
    private static readonly string[] SiNo = ["Sí", "No"];
    private static readonly string[] SiNoSinDato = ["Sí", "No", "Sin dato"];
    private static readonly string[] SiNoPendiente = ["Sí", "No", "Pendiente", "Sin derivación"];

    private static readonly Columna Dni = new("dni", "DNI", TipoDato.Texto);
    private static readonly Columna Id = new("id", "ID paciente", TipoDato.Texto) { Alias = ["ID"] };
    private static readonly Columna Nombre = new("nombre", "Nombre", TipoDato.Texto);
    private static readonly Columna Apellido = new("apellido", "Apellido", TipoDato.Texto);
    /// <summary>Algunas planillas actuales lo traen en una sola celda. Al importar se separa.</summary>
    private static readonly Columna NombreCompleto = new("nombreCompleto", "Nombre completo", TipoDato.Texto) { EnPlanilla = false };
    private static readonly Columna Nacimiento = new("fechaNacimiento", "Fecha de nacimiento", TipoDato.Fecha, Destino.Paciente, nameof(Paciente.FechaNacimiento))
        { Alias = ["fecha_nacimiento"] };
    private static readonly Columna Sexo = new("sexo", "Sexo", TipoDato.Texto, Destino.Paciente, nameof(Paciente.Sexo)) { Opciones = ["Femenino", "Masculino", "X"] };
    private static readonly Columna Telefono = new("telefono", "Teléfono", TipoDato.Texto, Destino.Paciente, nameof(Paciente.Telefono))
        { Alias = ["Contacto", "Nro de contacto"] };

    /// <summary>Una fila por paciente.</summary>
    public static readonly Hoja HojaRegistroUpcm = new(TipoHoja.RegistroUpcm, "Registro UPCM",
    [
        Dni, Id, Nombre, Apellido, NombreCompleto, Nacimiento, Sexo, Telefono,
        Registro("fechaIngreso", "Fecha de ingreso", TipoDato.Fecha, nameof(RegistroUpcm.FechaIngreso)) with { Alias = ["Fecha ingreso"] },
        Registro("edad", "Edad al ingreso", TipoDato.Entero, nameof(RegistroUpcm.EdadAlIngreso)) with { Alias = ["Edad"], Maximo = 120, SinAviso = true },
        Registro("obraSocial", "Obra social/sector", TipoDato.Texto, nameof(RegistroUpcm.ObraSocialSector)),
        Registro("motivo", "Motivo de ingreso", TipoDato.Texto, nameof(RegistroUpcm.MotivoIngreso)) with { Alias = ["Motivo ingreso"] },
        Registro("diagnosticos", "Diagnósticos CV/metabólicos", TipoDato.Texto, nameof(RegistroUpcm.DiagnosticosCVMetabolicos)),
        Factor("hta", "HTA", "HTA"),
        Factor("dm2", "DM2", "DM2"),
        Factor("dislipemia", "Dislipemia", "DISLIPEMIA"),
        Factor("obesidad", "Obesidad", "OBESIDAD"),
        Factor("tabaquismo", "Tabaquismo", "TABAQUISMO"),
        Factor("erc", "ERC", "ERC"),
        Factor("ecvPrevia", "ECV previa", "ECV_PREVIA"),
        new("otrosFactores", "Otros factores de riesgo", TipoDato.Texto, Destino.Factor, FactorRiesgoUpcm.Otros) { Alias = ["Factores_de_riesgo"] },
        Registro("riesgo", "Riesgo CV inicial", TipoDato.Texto, nameof(RegistroUpcm.RiesgoCVInicial)) with { Opciones = ["Bajo", "Moderado", "Alto", "Muy alto", "Sin clasificar"] },
        Registro("peso", "Peso inicial kg", TipoDato.Decimal, nameof(RegistroUpcm.PesoInicialKg)) with { Minimo = 20, Maximo = 400 },
        Registro("talla", "Talla m", TipoDato.Decimal, nameof(RegistroUpcm.TallaInicialM)) with { Minimo = 0.5m, Maximo = 2.5m },
        Registro("cintura", "Cintura inicial cm", TipoDato.Decimal, nameof(RegistroUpcm.CinturaInicialCm)) with { Minimo = 30, Maximo = 250 },
        Registro("pas", "PAS inicial", TipoDato.Entero, nameof(RegistroUpcm.PASInicial)) with { Minimo = 50, Maximo = 300 },
        Registro("pad", "PAD inicial", TipoDato.Entero, nameof(RegistroUpcm.PADInicial)) with { Minimo = 20, Maximo = 200 },
        Registro("hba1c", "HbA1c inicial", TipoDato.Decimal, nameof(RegistroUpcm.HbA1cInicial)) with { Minimo = 3, Maximo = 25 },
        Registro("ldl", "LDL inicial", TipoDato.Decimal, nameof(RegistroUpcm.LDLInicial)) with { Minimo = 1, Maximo = 1000 },
        Registro("tg", "TG inicial", TipoDato.Decimal, nameof(RegistroUpcm.TrigliceridosIniciales)) with { Minimo = 1, Maximo = 10000 },
        Registro("observaciones", "Observaciones", TipoDato.Texto, nameof(RegistroUpcm.Observaciones))
    ]);

    /// <summary>Una fila por visita. Es también el formato de las hojas mensuales, que además traen los datos de la persona.</summary>
    public static readonly Hoja HojaSeguimientoUpcm = new(TipoHoja.SeguimientoUpcm, "Seguimiento UPCM",
    [
        Dni, Id, Nombre, Apellido, NombreCompleto,
        Nacimiento with { EnPlanilla = false }, Sexo with { EnPlanilla = false }, Telefono with { EnPlanilla = false },
        Registro("edad", "Edad", TipoDato.Entero, nameof(RegistroUpcm.EdadAlIngreso)) with { Maximo = 120, SinAviso = true, EnPlanilla = false },
        new("otrosFactores", "Factores_de_riesgo", TipoDato.Texto, Destino.Factor, FactorRiesgoUpcm.Otros) { EnPlanilla = false },
        new("fecha", "Fecha", TipoDato.Fecha) { Alias = ["fecha_registro", "Fecha control"] },
        new("numero", "N° de control", TipoDato.Entero) { Alias = ["Cant_Consultas_cardiometabolicas", "N° control"] },
        new("cancelado", "¿Turno cancelado?", TipoDato.SiNo) { Opciones = SiNo },
        Atencion("circuito", "¿Circuito completo?", nameof(AtencionUpcm.CircuitoCompleto), ["Sí", "No", "Pendiente"]),
        Atencion("mismoDia", "¿Realizó el circuito el mismo día?", nameof(AtencionUpcm.RealizoCircuitoMismoDia),
            ["Sí", "No", "Pendiente", "Solo Nutrición", "Solo Psicología"]),
        new("derivaciones", "Derivaciones", TipoDato.Texto) { Alias = ["Derivaciones otorgadas"] },
        Atencion("nutricion", "¿Asistió a Nutrición?", nameof(AtencionUpcm.AsistioNutricion), SiNoPendiente),
        Atencion("psicologia", "¿Asistió a Psicología?", nameof(AtencionUpcm.AsistioPsicologia), SiNoPendiente),
        Atencion("estudiosPedidos", "Estudios pedidos", nameof(AtencionUpcm.EstudiosSolicitados), []),
        Atencion("estudiosRealizados", "¿Realizó los estudios?", nameof(AtencionUpcm.EstudiosRealizados),
            ["Sí", "No", "Volver a consultar", "En proceso"]) with { Alias = ["¿Paciente realizó con éxito los estudios solicitados?"] },
        Atencion("volvio", "¿Volvió después de los estudios?", nameof(AtencionUpcm.VolvioDespuesEstudios), SiNo) with
            { Alias = ["¿Paciente volvió despues de estudios?"] },
        Atencion("debeVolver", "¿Debe volver?", nameof(AtencionUpcm.DebeVolver), SiNo),
        Atencion("mapa", "¿Debe colocarse MAPA 24 hs?", nameof(AtencionUpcm.DebeColocarseMapa24hs), SiNo),
        Atencion("acumuladas", "Cantidad de veces asistidas", nameof(AtencionUpcm.CantidadAtencionesAcumuladas), []) with { Tipo = TipoDato.Entero },
        Atencion("motivoAusencia", "Motivo de ausencias o cancelaciones", nameof(AtencionUpcm.MotivoAusenciaCancelacion), []) with { Tipo = TipoDato.Texto },
        Atencion("calculoRiesgo", "¿Realizó cálculo de riesgo cardiometabólico?", nameof(AtencionUpcm.CalculoRiesgoRealizado), SiNo),
        Medicion("peso", "Peso kg", nameof(SeguimientoUpcm.PesoKg), 20, 400),
        Medicion("cintura", "Cintura cm", nameof(SeguimientoUpcm.CinturaCm), 30, 250),
        Medicion("pas", "PAS", nameof(SeguimientoUpcm.PAS), 50, 300) with { Tipo = TipoDato.Entero },
        Medicion("pad", "PAD", nameof(SeguimientoUpcm.PAD), 20, 200) with { Tipo = TipoDato.Entero },
        Medicion("hba1c", "HbA1c %", nameof(SeguimientoUpcm.HbA1c), 3, 25),
        Medicion("ldl", "LDL", nameof(SeguimientoUpcm.LDL), 1, 1000),
        Medicion("tg", "TG", nameof(SeguimientoUpcm.Trigliceridos), 1, 10000),
        Medicion("actividad", "Actividad física min/sem", nameof(SeguimientoUpcm.ActividadFisicaMinSemana), 0, 5000) with { Tipo = TipoDato.Entero },
        Medicion("adherencia", "Adherencia %", nameof(SeguimientoUpcm.AdherenciaPorcentaje), 0, 100),
        Control("tabaquismo", "Tabaquismo actual", TipoDato.Respuesta, nameof(SeguimientoUpcm.TabaquismoActual)) with { Opciones = ["Sí", "No", "Ex tabaquista"] },
        Control("hipoglucemias", "Hipoglucemias", TipoDato.Texto, nameof(SeguimientoUpcm.Hipoglucemias)),
        Control("eventos", "Eventos CV/internaciones", TipoDato.Texto, nameof(SeguimientoUpcm.EventosCVInternaciones)),
        Control("educacion", "Educación recibida", TipoDato.Texto, nameof(SeguimientoUpcm.EducacionRecibida)),
        Control("conducta", "Conducta/ajustes", TipoDato.Texto, nameof(SeguimientoUpcm.ConductaAjustes)),
        Control("proximo", "Próximo control", TipoDato.Fecha, nameof(SeguimientoUpcm.ProximoControl)) with { Futura = true },
        new("observaciones", "Observaciones", TipoDato.Texto)
    ]);

    /// <summary>Una fila por paciente.</summary>
    public static readonly Hoja HojaSaludFamiliar = new(TipoHoja.SaludFamiliar, "Salud Familiar",
    [
        Dni, Id, Nombre, Apellido, NombreCompleto, Nacimiento, Sexo, Telefono,
        Registro("fechaRegistro", "Fecha de registro", TipoDato.Fecha, nameof(RegistroSaludFamiliar.FechaRegistro)),
        Registro("fechaAsignacion", "Fecha de asignación al Equipo de Salud Familiar", TipoDato.Fecha, nameof(RegistroSaludFamiliar.FechaAsignacionEquipo)),
        Registro("edad", "Edad", TipoDato.Entero, nameof(RegistroSaludFamiliar.EdadAlRegistro)) with { Maximo = 120, SinAviso = true },
        Registro("circuito", "Tipo de circuito de Salud Familiar", TipoDato.Texto, nameof(RegistroSaludFamiliar.TipoCircuito)),
        Registro("medico", "Médico/a de Familia referente", TipoDato.Texto, nameof(RegistroSaludFamiliar.MedicoReferente)),
        Registro("localidad", "Localidad/Sector", TipoDato.Texto, nameof(RegistroSaludFamiliar.LocalidadSector)),
        Registro("motivo", "Motivo de incorporación", TipoDato.Texto, nameof(RegistroSaludFamiliar.MotivoIncorporacion)),
        Registro("antecedentes", "Antecedentes / Factores de riesgo", TipoDato.Texto, nameof(RegistroSaludFamiliar.AntecedentesFactoresRiesgo)),
        SiONo("cronica", "Enfermedad crónica (Sí/No)", nameof(RegistroSaludFamiliar.EnfermedadCronica)),
        SiONo("coordinacion", "Necesidad de coordinación interdisciplinaria (Sí/No)", nameof(RegistroSaludFamiliar.CoordinacionInterdisciplinaria)),
        Registro("fechaConsulta", "Fecha de consulta inicial integral", TipoDato.Fecha, nameof(RegistroSaludFamiliar.FechaConsultaInicial)),
        Registro("grupoRiesgo", "Grupo de riesgo inicial (A-D)", TipoDato.Texto, nameof(RegistroSaludFamiliar.GrupoRiesgoInicial)) with { Opciones = ["A", "B", "C", "D"] },
        SiONo("historia", "Historia clínica integral documentada (Sí/No)", nameof(RegistroSaludFamiliar.HistoriaClinicaDocumentada)),
        SiONo("vacunacion", "Vacunación y tamizajes al día (Sí/No)", nameof(RegistroSaludFamiliar.VacunacionTamizajesAlDia)),
        SiONo("evaluacion", "Evaluación familiar/social realizada (Sí/No)", nameof(RegistroSaludFamiliar.EvaluacionFamiliarSocial)),
        Registro("fechaPlan", "Fecha plan personalizado de cuidados", TipoDato.Fecha, nameof(RegistroSaludFamiliar.FechaPlanCuidados)),
        SiONo("plan", "Plan de cuidados registrado (Sí/No)", nameof(RegistroSaludFamiliar.PlanCuidadosRegistrado)),
        Registro("derivaciones", "Derivaciones", TipoDato.Texto, nameof(RegistroSaludFamiliar.DerivacionesTexto)),
        Registro("observaciones", "Observaciones", TipoDato.Texto, nameof(RegistroSaludFamiliar.Observaciones)),
        Registro("grupoFamiliar", "Grupo familiar", TipoDato.Texto, nameof(RegistroSaludFamiliar.GrupoFamiliar)),
        Gasto("laboratorio", "Laboratorio ($)", "LABORATORIO"),
        Gasto("electrocardiograma", "Electrocardiograma ($)", "ELECTROCARDIOGRAMA"),
        Gasto("mamografia", "Mamografía ($)", "MAMOGRAFIA"),
        Gasto("ecoDoppler", "Eco doppler ($)", "ECO_DOPPLER") with { Alias = ["ECO doppler color/Tonigenecologica/vascular/etc.."] },
        Gasto("radiografias", "Radiografías ($)", "RADIOGRAFIAS"),
        Gasto("otrosGastos", "Otros estudios ($)", "OTROS") with { Alias = ["OTROS (Estudios como CHAGAS, etc)"] }
    ]);

    /// <summary>
    /// Una consulta de Salud Familiar, o un turno cancelado. No es una hoja que se importe: se carga desde la ficha, y se
    /// exporta en una hoja solo para consultar.
    /// </summary>
    public static readonly Hoja HojaAtencionSaludFamiliar = new(TipoHoja.AtencionSaludFamiliar, "Atenciones de Salud Familiar",
    [
        new("fecha", "Fecha", TipoDato.Fecha, Destino.Atencion, nameof(AtencionSaludFamiliar.FechaAtencion)),
        new("cancelado", "¿Turno cancelado?", TipoDato.SiNo, Destino.Atencion, nameof(AtencionSaludFamiliar.TurnoCancelado)) { Opciones = SiNo },
        new("motivoConsulta", "Motivo de la consulta", TipoDato.Texto, Destino.Atencion, nameof(AtencionSaludFamiliar.MotivoConsulta)),
        new("medico", "Médico/a que atendió", TipoDato.Texto, Destino.Atencion, nameof(AtencionSaludFamiliar.MedicoAtendio)),
        new("peso", "Peso kg", TipoDato.Decimal, Destino.Atencion, nameof(AtencionSaludFamiliar.PesoKg)) { Minimo = 2, Maximo = 400 },
        new("pas", "PAS", TipoDato.Entero, Destino.Atencion, nameof(AtencionSaludFamiliar.PAS)) { Minimo = 50, Maximo = 300 },
        new("pad", "PAD", TipoDato.Entero, Destino.Atencion, nameof(AtencionSaludFamiliar.PAD)) { Minimo = 20, Maximo = 200 },
        new("derivaciones", "Derivaciones", TipoDato.Texto, Destino.Atencion, nameof(AtencionSaludFamiliar.Derivaciones)),
        new("debeVolver", "¿Debe volver?", TipoDato.Respuesta, Destino.Atencion, nameof(AtencionSaludFamiliar.DebeVolver)) { Opciones = SiNo },
        // No está en la planilla de Salud Familiar: se carga en la ficha, y se avisa el día anterior.
        new("proximo", "Próximo turno", TipoDato.Fecha, Destino.Atencion, nameof(AtencionSaludFamiliar.ProximoTurno)) { Futura = true, EnPlanilla = false },
        new("motivoAusencia", "Motivo de la cancelación", TipoDato.Texto, Destino.Atencion, nameof(AtencionSaludFamiliar.MotivoAusenciaCancelacion)),
        new("observaciones", "Observaciones", TipoDato.Texto, Destino.Atencion, nameof(AtencionSaludFamiliar.Observaciones))
    ]);

    public static readonly IReadOnlyList<Hoja> Hojas = [HojaRegistroUpcm, HojaSeguimientoUpcm, HojaSaludFamiliar];

    private static Columna Registro(string clave, string titulo, TipoDato tipo, string propiedad) =>
        new(clave, titulo, tipo, Destino.Registro, propiedad);
    private static Columna SiONo(string clave, string titulo, string propiedad) =>
        new(clave, titulo, TipoDato.SiNo, Destino.Registro, propiedad) { Opciones = SiNo };
    private static Columna Factor(string clave, string titulo, string codigo) =>
        new(clave, titulo, TipoDato.Factor, Destino.Factor, codigo) { Opciones = SiNoSinDato };
    private static Columna Atencion(string clave, string titulo, string propiedad, string[] opciones) =>
        new(clave, titulo, TipoDato.Respuesta, Destino.Atencion, propiedad) { Opciones = opciones };
    private static Columna Control(string clave, string titulo, TipoDato tipo, string propiedad) =>
        new(clave, titulo, tipo, Destino.Seguimiento, propiedad);
    private static Columna Medicion(string clave, string titulo, string propiedad, decimal minimo, decimal maximo) =>
        new(clave, titulo, TipoDato.Decimal, Destino.Seguimiento, propiedad) { Minimo = minimo, Maximo = maximo };
    private static Columna Gasto(string clave, string titulo, string categoria) =>
        new(clave, titulo, TipoDato.Importe, Destino.Gasto, categoria) { Maximo = 1_000_000_000 };

    /// <summary>Encabezados de las planillas actuales que no se importan porque salen de los demás datos.</summary>
    private static readonly HashSet<string> Calculadas = new[]
    {
        "IMC inicial", "Δ peso kg", "% cambio peso", "Δ cintura", "PA en meta", "Δ HbA1c", "HbA1c en meta", "Δ LDL",
        "LDL en meta", "TG en meta", "AF en meta", "Adherencia en meta", "Estado global",
        "Días afiliación → asignación ESF", "Cumple tiempo asignación (≤7 días)", "Días asignación → consulta inicial",
        "Cumple tiempo consulta inicial (≤30 días)", "Días consulta inicial → plan de cuidados",
        "Cumple tiempo plan de cuidados (≤7 días)", "Gastos Totales por afiliados"
    }.Select(Normalizar).ToHashSet();

    public static bool EsCalculada(string encabezado) => Calculadas.Contains(Normalizar(encabezado));

    /// <summary>
    /// Qué hoja es según sus encabezados. El nombre de la hoja no importa (en la planilla mensual es el mes)
    /// y las columnas pueden estar en cualquier orden.
    /// </summary>
    public static Hoja? Reconocer(IReadOnlyCollection<string> encabezados)
    {
        bool Es(Hoja hoja, params string[] claves)
        {
            var presentes = encabezados.Select(e => hoja.PorEncabezado(e)?.Clave).ToHashSet();
            return (presentes.Contains("id") || presentes.Contains("dni")) && claves.All(presentes.Contains);
        }
        return Es(HojaSaludFamiliar, "circuito", "medico") ? HojaSaludFamiliar
            : Es(HojaRegistroUpcm, "motivo", "hta") ? HojaRegistroUpcm
            : Es(HojaSeguimientoUpcm, "fecha", "numero") ? HojaSeguimientoUpcm
            : null;
    }

    /// <summary>Minúsculas, sin acentos, espacios ni signos: "¿Circuito Completo?" y "circuito completo" son iguales.</summary>
    public static string Normalizar(string texto)
    {
        var resultado = new StringBuilder();
        foreach (var c in texto.Normalize(NormalizationForm.FormD))
            if (char.IsLetterOrDigit(c)) // los acentos quedan como un carácter aparte, que no es letra
                resultado.Append(char.ToLower(c, CultureInfo.InvariantCulture));
        return resultado.ToString();
    }
}
