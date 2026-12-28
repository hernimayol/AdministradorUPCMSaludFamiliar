using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using ISSUNNE.Api.DTOs;

namespace ISSUNNE.Api.Data;

/// <summary>Pasa los registros de auditoría, que guardan tablas y columnas, a textos para mostrar.</summary>
public static partial class LectorAuditoria
{
    private static readonly CultureInfo Argentina = CultureInfo.GetCultureInfo("es-AR");
    public static readonly TimeZoneInfo Zona = TimeZoneInfo.FindSystemTimeZoneById("America/Argentina/Buenos_Aires");

    private static readonly Dictionary<string, string> Tablas = new()
    {
        ["Pacientes"] = "Datos personales",
        ["PacientePrograma"] = "Programa del paciente",
        ["RegistroUPCM"] = "Datos de ingreso a UPCM",
        ["FactoresRiesgoUPCM"] = "Factor de riesgo",
        ["AtencionesUPCM"] = "Atención de UPCM",
        ["SeguimientosUPCM"] = "Mediciones de UPCM",
        ["RegistroSaludFamiliar"] = "Registro de Salud Familiar",
        ["GastosSaludFamiliar"] = "Gasto de Salud Familiar",
        ["GastosUPCM"] = "Gasto de UPCM",
        ["AtencionesSF"] = "Atención de Salud Familiar",
        ["FamiliaresSF"] = "Familiar afiliado",
        ["TiposGasto"] = "Tipo de gasto",
        ["Derivaciones"] = "Derivación",
        ["MetasUPCM"] = "Meta de UPCM",
        ["Importaciones"] = "Importación",
        ["Usuarios"] = "Usuario",
        ["UsuarioRoles"] = "Perfil de usuario",
        ["Auditoria"] = "Auditoría"
    };

    /// <summary>Datos internos, o que ya se muestran de otra forma en el registro.</summary>
    private static readonly HashSet<string> Ocultas =
    [
        "PacienteId", "PacienteProgramaId", "SedeId", "UsuarioId", "RegistroUPCMId", "RegistroSFId", "FactorRiesgoId", "AtencionUPCMId",
        "SeguimientoUPCMId", "GastoId", "TipoGastoId", "Orden", "AtencionSFId", "FamiliarId", "DerivacionId", "ImportacionId", "FechaAlta", "FechaImportacion", "FuenteHoja", "FilaOrigen",
        "UserName", "EmailConfirmed", "PhoneNumber", "PhoneNumberConfirmed", "TwoFactorEnabled", "LockoutEnabled", "sede",
        "Importaciones.Observaciones" // todas las hojas leídas del archivo
    ];

    /// <summary>Los que no se entienden, o quedan sin acentos, al separar en palabras el nombre de la columna.</summary>
    private static readonly Dictionary<string, string> Columnas = new()
    {
        ["DNIValidado"] = "DNI validado", ["Telefono"] = "Teléfono", ["ObservacionesIdentidad"] = "Observaciones sobre la identidad",
        ["FechaNacimiento"] = "Fecha de nacimiento", ["ProgramaId"] = "Programa", ["RolId"] = "Perfil", ["CodigoOrigen"] = "Código de origen",
        ["FechaIngreso"] = "Fecha de ingreso", ["FechaEgreso"] = "Fecha de la baja", ["PacientePrograma.Observaciones"] = "Motivo de la baja", ["IdPacienteOrigen"] = "ID en la planilla",
        ["EdadAlIngreso"] = "Edad al ingreso", ["ObraSocialSector"] = "Obra social / sector", ["MotivoIngreso"] = "Motivo de ingreso",
        ["DiagnosticosCVMetabolicos"] = "Diagnósticos CV / metabólicos", ["RiesgoCVInicial"] = "Riesgo CV inicial",
        ["PesoInicialKg"] = "Peso inicial kg", ["TallaInicialM"] = "Talla inicial m", ["CinturaInicialCm"] = "Cintura inicial cm",
        ["PASInicial"] = "PAS inicial", ["PADInicial"] = "PAD inicial", ["HbA1cInicial"] = "HbA1c inicial", ["LDLInicial"] = "LDL inicial",
        ["TrigliceridosIniciales"] = "Triglicéridos iniciales", ["MetaHbA1c"] = "Meta de HbA1c del paciente",
        ["MotivoMetaHbA1c"] = "Motivo de la meta de HbA1c", ["CodigoFactor"] = "Factor", ["NumeroAtencion"] = "N° de atención",
        ["CantidadAtencionesAcumuladas"] = "Atenciones acumuladas", ["FechaAtencion"] = "Fecha de atención",
        ["TurnoCancelado"] = "¿Turno cancelado?", ["CircuitoCompleto"] = "¿Circuito completo?",
        ["RealizoCircuitoMismoDia"] = "¿Realizó el circuito el mismo día?", ["AsistioNutricion"] = "¿Asistió a Nutrición?",
        ["AsistioPsicologia"] = "¿Asistió a Psicología?", ["DebeVolver"] = "¿Debe volver?",
        ["DebeColocarseMapa24hs"] = "¿Debe colocarse MAPA 24 hs?", ["EstudiosRealizados"] = "¿Realizó los estudios?",
        ["VolvioDespuesEstudios"] = "¿Volvió después de los estudios?", ["MotivoAusenciaCancelacion"] = "Motivo de ausencia o cancelación",
        ["CalculoRiesgoRealizado"] = "¿Se calculó el riesgo?", ["NumeroControl"] = "N° de control", ["FechaControl"] = "Fecha de control",
        ["PesoKg"] = "Peso kg", ["CinturaCm"] = "Cintura cm", ["HbA1c"] = "HbA1c", ["Trigliceridos"] = "Triglicéridos",
        ["ActividadFisicaMinSemana"] = "Actividad física (min por semana)", ["AdherenciaPorcentaje"] = "Adherencia %",
        ["EventosCVInternaciones"] = "Eventos CV / internaciones", ["EducacionRecibida"] = "Educación recibida",
        ["ConductaAjustes"] = "Conducta / ajustes", ["ProximoControl"] = "Próximo control", ["ProximoTurno"] = "Próximo turno", ["NumeroPacienteOrigen"] = "N° en la planilla",
        ["FechaRegistro"] = "Fecha de registro", ["FechaAsignacionEquipo"] = "Fecha de asignación de equipo",
        ["MedicoReferente"] = "Médico/a referente", ["LocalidadSector"] = "Localidad / sector",
        ["MotivoIncorporacion"] = "Motivo de incorporación", ["AntecedentesFactoresRiesgo"] = "Antecedentes / factores de riesgo",
        ["EnfermedadCronica"] = "Enfermedad crónica", ["CoordinacionInterdisciplinaria"] = "Coordinación interdisciplinaria",
        ["FechaConsultaInicial"] = "Fecha de consulta inicial", ["HistoriaClinicaDocumentada"] = "Historia clínica documentada",
        ["VacunacionTamizajesAlDia"] = "Vacunación y tamizajes al día", ["EvaluacionFamiliarSocial"] = "Evaluación familiar y social",
        ["FechaPlanCuidados"] = "Fecha del plan de cuidados", ["PlanCuidadosRegistrado"] = "Plan de cuidados registrado",
        ["DerivacionesTexto"] = "Derivaciones", ["PoseeFamiliaresAfiliados"] = "¿Posee familiares afiliados de ISSUNNE?",
        ["MotivoConsulta"] = "Motivo de la consulta", ["MedicoAtendio"] = "Médico/a que atendió", ["NombreCompleto"] = "Nombre completo", ["Categoria"] = "Estudio o atención", ["Clase"] = "Estudio o atención con un profesional", ["Profesion"] = "Profesión o programa",
        ["FechaTurno"] = "Fecha del turno", ["Asistio"] = "¿Asistió?", ["Codigo"] = "Código", ["NombreArchivo"] = "Archivo",
        ["PasswordHash"] = "Contraseña", ["DebeCambiarPassword"] = "Debe cambiar la contraseña", ["LockoutEnd"] = "Cuenta bloqueada hasta",
        ["dni"] = "DNI buscado", ["nombre"] = "Nombre buscado", ["pacientes"] = "Pacientes",
        // Lo que se borró de cada acción, cuando se borran los registros vencidos.
        ["Auditoria.ALTA"] = "Cargas", ["Auditoria.MODIFICACION"] = "Cambios", ["Auditoria.BAJA"] = "Borrados",
        ["Auditoria.CONSULTA"] = "Fichas vistas", ["Auditoria.BUSQUEDA"] = "Búsquedas", ["Auditoria.EXPORTACION"] = "Exportaciones"
    };

    public static string Tabla(string entidad) => Tablas.GetValueOrDefault(entidad, entidad);

    public static string Columna(string entidad, string columna) =>
        Columnas.GetValueOrDefault($"{entidad}.{columna}") ?? Columnas.GetValueOrDefault(columna) ?? EnPalabras(columna);

    /// <summary>Un valor suelto, con el mismo formato.</summary>
    public static string? Mostrar(object? valor) => Texto(JsonSerializer.SerializeToElement(valor));

    /// <param name="referencias">Nombre de los programas y los perfiles, por columna e Id.</param>
    public static List<DatoAuditadoResponse> Datos(
        string entidad, string accion, string? detalle, IReadOnlyDictionary<(string Columna, string Id), string> referencias)
    {
        var datos = new List<DatoAuditadoResponse>();
        if (detalle is null)
            return datos;
        using var json = JsonDocument.Parse(detalle);
        foreach (var p in json.RootElement.EnumerateObject())
        {
            if (Ocultas.Contains(p.Name) || Ocultas.Contains($"{entidad}.{p.Name}"))
                continue;
            var (antes, despues) = accion switch
            {
                "MODIFICACION" => (Leer(p.Name, p.Value.GetProperty("antes")), Leer(p.Name, p.Value.GetProperty("despues"))),
                "BAJA" => (Leer(p.Name, p.Value), null),
                _ => (null, Leer(p.Name, p.Value))
            };
            if (antes is not null || despues is not null)
                datos.Add(new DatoAuditadoResponse(Columna(entidad, p.Name), antes, despues));
        }
        return datos;

        string? Leer(string columna, JsonElement valor) => referencias.GetValueOrDefault((columna, valor.GetRawText())) ?? Texto(valor);
    }

    private static string? Texto(JsonElement valor) => valor.ValueKind switch
    {
        JsonValueKind.Null => null,
        JsonValueKind.True => "Sí",
        JsonValueKind.False => "No",
        JsonValueKind.Array => valor.GetArrayLength().ToString(Argentina),
        JsonValueKind.Number => valor.GetDecimal().ToString("0.##", Argentina),
        JsonValueKind.String => TextoOFecha(valor.GetString()!),
        _ => valor.GetRawText()
    };

    /// <summary>Las fechas quedan como dd/mm/aaaa. Las que tienen hora y huso horario, con la hora de Argentina.</summary>
    private static string? TextoOFecha(string texto)
    {
        if (texto.Length == 0)
            return null;
        if (FechaSola().IsMatch(texto))
            return $"{texto[8..10]}/{texto[5..7]}/{texto[..4]}";
        return FechaConHuso().IsMatch(texto) && DateTimeOffset.TryParse(texto, CultureInfo.InvariantCulture, out var fecha)
            ? TimeZoneInfo.ConvertTime(fecha, Zona).ToString("dd/MM/yyyy HH:mm", CultureInfo.InvariantCulture)
            : texto;
    }

    /// <summary>"TipoCircuito" queda "Tipo circuito". Así también se entiende una columna nueva que no esté en la lista.</summary>
    private static string EnPalabras(string columna) =>
        string.Join(' ', CambioDePalabra().Split(columna)
            .Select((p, i) => i == 0 || p.All(char.IsUpper) ? p : p.ToLowerInvariant()));

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T00:00:00(Z|[+-]\d{2}:\d{2})?$")]
    private static partial Regex FechaSola();

    [GeneratedRegex(@"^\d{4}-\d{2}-\d{2}T.*(Z|[+-]\d{2}:\d{2})$")]
    private static partial Regex FechaConHuso();

    [GeneratedRegex(@"(?<=[a-z])(?=[A-Z])|(?<=[A-Z])(?=[A-Z][a-z])")]
    private static partial Regex CambioDePalabra();
}
