using System.Text.Encodings.Web;
using System.Text.Json;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Planillas;

/// <summary>Un error impide cargar la fila. Un aviso solo informa.</summary>
public sealed record Mensaje(string? Columna, string Texto, bool Error);

/// <summary>Lo que se guarda en FilaImportacion.MensajeValidacion.</summary>
/// <param name="Accion">ALTA, VINCULO (ya está registrado y se suma al programa en la sede), ACTUALIZACION o SIN_CAMBIOS. Null si la fila no se carga.</param>
public sealed record Evaluacion(string? Accion, IReadOnlyList<Mensaje> Mensajes);

/// <summary>
/// Valida las filas y arma los pacientes, registros, visitas y gastos en el contexto, sin guardar.
/// La revisión previa y la confirmación usan este mismo código: la primera descarta el resultado y la segunda lo guarda.
/// Nunca pisa un dato ya cargado: solo completa los que faltan. Por eso se puede importar dos veces el mismo archivo.
/// </summary>
public sealed class Importador(IssunneDbContext db)
{
    public static readonly JsonSerializerOptions Json = new(JsonSerializerDefaults.Web) { Encoder = JavaScriptEncoder.UnsafeRelaxedJsonEscaping };

    /// <summary>Un texto que vino en lugar de un Sí/No o de un importe.</summary>
    private sealed record Nota(string Texto);

    private sealed record Identidad(string? Dni, string? Id, string? Nombre, string? Apellido)
    {
        public string? Completo => Nombre is null ? null : $"{Nombre} {Apellido}".Trim();
    }

    private Sede _sede = null!;
    private Dictionary<string, short> _programas = [];
    private List<Paciente> _pacientes = []; // los de la sede
    private Dictionary<string, Paciente> _porDni = [];
    private Dictionary<(short Programa, string Id), Paciente> _porId = [];

    /// <summary>Completa el estado y los mensajes de cada fila. Devuelve el paciente de las que se pueden cargar.</summary>
    public async Task<Dictionary<FilaImportacion, Paciente>> EvaluarAsync(
        IReadOnlyCollection<FilaImportacion> filas, Sede sede, CancellationToken cancellationToken)
    {
        _sede = sede;
        var leidas = filas.Select(f => (Fila: f, Hoja: HojaDe(f), Valores: ValoresDe(f))).ToList();
        await CargarAsync(leidas.Select(l => Valores.Dni(Texto(l.Valores, "dni")).Valor).OfType<string>().ToHashSet(), cancellationToken);

        var aCargar = leidas.Where(l => l.Fila.EstadoValidacion != FilaImportacion.Excluida).ToList();
        var repetidas = Repetidas(aCargar);
        var resultado = new Dictionary<FilaImportacion, Paciente>();
        // Primero los registros, para que el seguimiento encuentre a los pacientes nuevos del mismo archivo.
        foreach (var (fila, hoja, valores) in aCargar.OrderBy(l => l.Hoja.Tipo == TipoHoja.SeguimientoUpcm))
        {
            var mensajes = new List<Mensaje>(repetidas.GetValueOrDefault(fila) ?? []);
            var (accion, paciente) = Procesar(fila, hoja, valores, mensajes);
            fila.EstadoValidacion = paciente is null ? FilaImportacion.Observada : FilaImportacion.Aceptada;
            fila.MensajeValidacion = JsonSerializer.Serialize(new Evaluacion(accion, mensajes), Json);
            if (paciente is not null)
                resultado[fila] = paciente;
        }
        foreach (var (fila, _, _) in leidas.Where(l => l.Fila.EstadoValidacion == FilaImportacion.Excluida))
            fila.MensajeValidacion = JsonSerializer.Serialize(new Evaluacion(null, []), Json);
        return resultado;
    }

    public static Hoja HojaDe(FilaImportacion fila) => Catalogo.Hojas.Single(h => h.Tipo.ToString() == fila.TipoHoja);

    /// <summary>Lo que vino en el archivo, con las correcciones del usuario.</summary>
    public static Dictionary<string, string> ValoresDe(FilaImportacion fila)
    {
        var valores = JsonSerializer.Deserialize<Dictionary<string, string>>(fila.DatosOriginales) ?? [];
        if (fila.Correcciones is not null)
            foreach (var (clave, valor) in JsonSerializer.Deserialize<Dictionary<string, string>>(fila.Correcciones) ?? [])
                valores[clave] = valor;
        return valores;
    }

    private async Task CargarAsync(HashSet<string> dnis, CancellationToken cancellationToken)
    {
        _programas = await db.Programas.ToDictionaryAsync(p => p.Codigo, p => p.ProgramaId, cancellationToken);
        var vinculos = await db.PacienteProgramas.Where(v => v.SedeId == _sede.SedeId)
            .Include(v => v.Paciente)
            .Include(v => v.RegistroUpcm!.Factores)
            .Include(v => v.RegistroUpcm!.Atenciones)
            .Include(v => v.RegistroUpcm!.Seguimientos)
            .Include(v => v.RegistroSaludFamiliar!.Gastos)
            .AsSplitQuery().ToListAsync(cancellationToken);
        _pacientes = vinculos.Select(v => v.Paciente).Distinct().ToList();

        // Puede ser un paciente de la otra sede: es la misma persona, y se le suma esta.
        var validados = await db.Pacientes.Where(p => p.DNIValidado && dnis.Contains(p.DNI!)).ToListAsync(cancellationToken);
        _porDni = [];
        foreach (var paciente in validados.Concat(_pacientes.Where(p => p.DNI is not null)))
            _porDni.TryAdd(paciente.DNI!, paciente);

        _porId = [];
        foreach (var vinculo in vinculos)
            if ((vinculo.RegistroUpcm?.IdPacienteOrigen ?? vinculo.RegistroSaludFamiliar?.NumeroPacienteOrigen) is { } id)
                _porId.TryAdd((vinculo.ProgramaId, id), vinculo.Paciente);
    }

    /// <summary>
    /// Filas del archivo con el mismo DNI o ID y nombres distintos. Si ya hay un paciente cargado con ese DNI o ID,
    /// cada fila se compara con él. Si no, no se sabe cuál está bien: se observan todas.
    /// </summary>
    private Dictionary<FilaImportacion, List<Mensaje>> Repetidas(
        IReadOnlyCollection<(FilaImportacion Fila, Hoja Hoja, Dictionary<string, string> Valores)> filas)
    {
        var resultado = new Dictionary<FilaImportacion, List<Mensaje>>();
        var personas = filas.Select(f => (f.Fila, f.Hoja, Persona: Identificar(f.Valores))).Where(f => f.Persona.Completo is not null).ToList();

        Marcar("dni", "El DNI", personas.Where(f => f.Persona.Dni is not null && !_porDni.ContainsKey(f.Persona.Dni)).GroupBy(f => f.Persona.Dni!));
        foreach (var programa in personas.Where(f => f.Persona.Id is not null).GroupBy(f => f.Hoja.Programa))
            Marcar("id", "El ID", programa.Where(f => !_porId.ContainsKey((_programas[programa.Key], f.Persona.Id!))).GroupBy(f => f.Persona.Id!));
        return resultado;

        void Marcar(string columna, string dato, IEnumerable<IGrouping<string, (FilaImportacion Fila, Hoja, Identidad Persona)>> grupos)
        {
            foreach (var grupo in grupos.Where(g => g.Any(f => !Valores.MismoNombre(f.Persona.Completo!, g.First().Persona.Completo!))))
            {
                var donde = string.Join(", ", grupo.Take(5).Select(f => $"{f.Fila.Hoja} {f.Fila.NumeroFilaOrigen}"));
                foreach (var (fila, _, _) in grupo)
                {
                    if (!resultado.TryGetValue(fila, out var mensajes))
                        resultado[fila] = mensajes = [];
                    mensajes.Add(new Mensaje(columna, $"{dato} se repite con nombres distintos (filas: {donde}).", true));
                }
            }
        }
    }

    private static Identidad Identificar(Dictionary<string, string> valores)
    {
        var nombre = Texto(valores, "nombre");
        var apellido = Texto(valores, "apellido");
        if (nombre is null && Texto(valores, "nombreCompleto") is { } completo)
            (nombre, apellido) = Valores.Separar(completo);
        return new Identidad(Valores.Dni(Texto(valores, "dni")).Valor, Texto(valores, "id"), nombre, apellido);
    }

    private (string? Accion, Paciente? Paciente) Procesar(
        FilaImportacion fila, Hoja hoja, Dictionary<string, string> valores, List<Mensaje> mensajes)
    {
        var datos = Convertir(hoja, valores, mensajes);
        var persona = Identificar(valores);
        var programaId = _programas[hoja.Programa];
        if (Valores.Dni(Texto(valores, "dni")).Error is { } errorDni)
            mensajes.Add(new Mensaje("dni", $"DNI: {errorDni}.", true));
        if (hoja.Tipo == TipoHoja.SeguimientoUpcm && Texto(valores, "fecha") is null)
            mensajes.Add(new Mensaje("fecha", "Falta la fecha de la visita.", true));

        var paciente = Buscar(persona, hoja, programaId, mensajes);
        if (mensajes.Any(m => m.Error))
            return (null, null);

        var accion = "SIN_CAMBIOS";
        if (paciente is null)
        {
            accion = "ALTA";
            paciente = new Paciente
            {
                Nombre = persona.Nombre!, Apellido = persona.Apellido,
                DNI = persona.Dni, DNIValidado = persona.Dni is not null,
                FechaAlta = DateTime.UtcNow, Activo = true
            };
            db.Pacientes.Add(paciente);
            _pacientes.Add(paciente);
            if (persona.Dni is null)
                mensajes.Add(new Mensaje("dni", "Sin DNI: queda identificado solo por el ID y el nombre.", false));
            if (Texto(valores, "nombre") is null && !Texto(valores, "nombreCompleto")!.Contains(','))
                mensajes.Add(new Mensaje("nombre", $"Revisá el nombre: se separó en nombre «{persona.Nombre}» y apellido «{persona.Apellido}».", false));
        }
        else
        {
            var cambio = false;
            if (persona.Dni is not null && !paciente.DNIValidado)
            {
                paciente.DNI = persona.Dni;
                paciente.DNIValidado = cambio = true;
            }
            if (paciente.Apellido is null && Texto(valores, "apellido") is { } apellido)
            {
                paciente.Apellido = apellido;
                cambio = true;
            }
            if (cambio) accion = "ACTUALIZACION";
        }
        if (persona.Dni is not null)
            _porDni[persona.Dni] = paciente;

        var fecha = new[] { "fecha", "fechaIngreso", "fechaRegistro" }
            .Select(clave => datos.GetValueOrDefault(clave) as DateTime?).FirstOrDefault(f => f is not null);
        var vinculo = paciente.Programas.FirstOrDefault(v => v.ProgramaId == programaId && v.SedeId == _sede.SedeId);
        if (vinculo is null)
        {
            if (accion != "ALTA")
            {
                accion = "VINCULO";
                if (!_pacientes.Contains(paciente))
                {
                    _pacientes.Add(paciente);
                    mensajes.Add(new Mensaje("dni",
                        "Ya hay una persona registrada con ese DNI: se agrega a esta sede y se conservan los datos que ya tiene.", false));
                }
            }
            vinculo = new PacientePrograma { ProgramaId = programaId, SedeId = _sede.SedeId, Estado = "ACTIVO", CodigoOrigen = persona.Id };
            paciente.Programas.Add(vinculo);
        }
        // La fecha de ingreso es la más antigua que aparezca: la planilla mensual puede importarse antes que el registro.
        if (fecha is not null && (vinculo.FechaIngreso is null || fecha < vinculo.FechaIngreso))
        {
            vinculo.FechaIngreso = fecha;
            if (accion == "SIN_CAMBIOS") accion = "ACTUALIZACION";
        }

        var cambios = hoja.Tipo == TipoHoja.SaludFamiliar
            ? CargarSaludFamiliar(vinculo, hoja, persona, datos, mensajes)
            : CargarUpcm(fila, vinculo, hoja, persona, datos, mensajes);
        foreach (var columna in Columnas(hoja, Destino.Paciente, datos))
            cambios |= Poner(paciente, columna.Propiedad, datos[columna.Clave], columna, mensajes);
        if (persona.Id is not null)
            _porId.TryAdd((programaId, persona.Id), paciente);

        return (cambios && accion == "SIN_CAMBIOS" ? "ACTUALIZACION" : accion, paciente);
    }

    /// <summary>
    /// El DNI identifica a la persona. Sin DNI se usa el ID de la planilla. En los dos casos el nombre tiene que
    /// coincidir: un DNI o un ID mal cargado no puede mezclar a dos personas. Null: es un paciente nuevo, o hay errores.
    /// </summary>
    private Paciente? Buscar(Identidad persona, Hoja hoja, short programaId, List<Mensaje> mensajes)
    {
        var porDni = persona.Dni is null ? null : _porDni.GetValueOrDefault(persona.Dni);
        var porId = persona.Id is null ? null : _porId.GetValueOrDefault((programaId, persona.Id));
        bool OtroNombre(Paciente p) => persona.Completo is not null && !Valores.MismoNombre(persona.Completo, NombreDe(p));

        if (porDni is not null && OtroNombre(porDni))
            Error("dni", "Ese DNI ya está registrado con otro nombre.");
        else if (porId is not null && OtroNombre(porId))
            Error("id", "Ese ID ya lo tiene otro paciente de la sede.");
        else if (porDni is not null && porId is not null && porDni != porId)
            Error("id", "El DNI y el ID corresponden a dos pacientes distintos.");
        else if (porDni is null && porId is { DNI: { } dni } && persona.Dni is not null && dni != persona.Dni)
            Error("dni", "El paciente con ese ID está registrado con otro DNI.");
        if (porDni is not null || porId is not null)
            return porDni ?? porId;

        if (persona.Completo is null)
            Error(hoja.Tipo == TipoHoja.SeguimientoUpcm ? "id" : "nombre", hoja.Tipo == TipoHoja.SeguimientoUpcm
                ? "No hay un paciente con ese DNI o ID. Importá primero el registro, o completá el nombre."
                : "Falta el nombre.");
        else if (_pacientes.Any(p => Valores.MismoNombre(persona.Completo, NombreDe(p))))
        {
            if (persona.Dni is null && persona.Id is null)
                Error("dni", "Ya hay un paciente con ese nombre en la sede. Completá el DNI o el ID para saber si es la misma persona.");
            else
                mensajes.Add(new Mensaje("dni", "Hay otro paciente con un nombre parecido en la sede. Si es la misma persona, completá su DNI o corregí el ID.", false));
        }
        return null;

        void Error(string columna, string texto) => mensajes.Add(new Mensaje(columna, texto, true));
    }

    private bool CargarUpcm(FilaImportacion fila, PacientePrograma vinculo, Hoja hoja, Identidad persona,
        Dictionary<string, object> datos, List<Mensaje> mensajes)
    {
        var cambios = vinculo.RegistroUpcm is null;
        var registro = vinculo.RegistroUpcm ??= new RegistroUpcm();
        if (persona.Id is not null)
            cambios |= Poner(registro, nameof(RegistroUpcm.IdPacienteOrigen), persona.Id, hoja.PorClave("id")!, mensajes);
        foreach (var columna in Columnas(hoja, Destino.Registro, datos))
            cambios |= Poner(registro, columna.Propiedad, datos[columna.Clave], columna, mensajes);
        foreach (var columna in Columnas(hoja, Destino.Factor, datos))
            cambios |= CargarFactor(registro, columna, datos[columna.Clave], mensajes);
        if (hoja.Tipo != TipoHoja.SeguimientoUpcm)
            return cambios;

        var fecha = (DateTime)datos["fecha"];
        var numero = datos.GetValueOrDefault("numero") is decimal n ? (short?)n : null;
        var mediciones = Columnas(hoja, Destino.Seguimiento, datos).ToList();
        var asistencia = Columnas(hoja, Destino.Atencion, datos).ToList();
        if (mediciones.Count > 0)
        {
            var seguimiento = registro.Seguimientos.FirstOrDefault(s => s.FechaControl == fecha && MismoNumero(s.NumeroControl));
            if (seguimiento is null)
            {
                seguimiento = new SeguimientoUpcm { FechaControl = fecha, NumeroControl = numero, FuenteHoja = Fuente(), FilaOrigen = fila.NumeroFilaOrigen };
                registro.Seguimientos.Add(seguimiento);
                cambios = true;
            }
            foreach (var columna in mediciones)
                cambios |= Poner(seguimiento, columna.Propiedad, datos[columna.Clave], columna, mensajes);
            cambios |= PonerTexto(seguimiento, nameof(SeguimientoUpcm.Derivaciones), "derivaciones");
            cambios |= PonerTexto(seguimiento, nameof(SeguimientoUpcm.Observaciones), "observaciones");
        }
        if (asistencia.Count > 0 || mediciones.Count == 0)
        {
            var atencion = registro.Atenciones.FirstOrDefault(a => a.FechaAtencion == fecha && MismoNumero(a.NumeroAtencion));
            if (atencion is null)
            {
                atencion = new AtencionUpcm { FechaAtencion = fecha, NumeroAtencion = numero, FuenteHoja = Fuente(), FilaOrigen = fila.NumeroFilaOrigen };
                registro.Atenciones.Add(atencion);
                cambios = true;
            }
            foreach (var columna in asistencia)
                cambios |= Poner(atencion, columna.Propiedad, datos[columna.Clave], columna, mensajes);
            cambios |= PonerTexto(atencion, nameof(AtencionUpcm.DerivacionesOtorgadas), "derivaciones");
            cambios |= PonerTexto(atencion, nameof(AtencionUpcm.Observaciones), "observaciones");
        }
        return cambios;

        bool MismoNumero(short? otro) => numero is null || otro is null || numero == otro;
        string Fuente() => fila.Hoja.Length > 80 ? fila.Hoja[..80] : fila.Hoja;
        bool PonerTexto(object visita, string propiedad, string clave) =>
            datos.TryGetValue(clave, out var texto) && Poner(visita, propiedad, texto, hoja.PorClave(clave)!, mensajes);
    }

    private static bool CargarFactor(RegistroUpcm registro, Columna columna, object valor, List<Mensaje> mensajes)
    {
        var factor = registro.Factores.FirstOrDefault(f => f.CodigoFactor == columna.Propiedad);
        var nuevo = factor is null;
        if (factor is null)
            registro.Factores.Add(factor = new FactorRiesgoUpcm { CodigoFactor = columna.Propiedad });

        if (valor is bool presente)
            return nuevo | Poner(factor, nameof(FactorRiesgoUpcm.Presente), presente, columna, mensajes);
        if (valor is Nota nota)
            return nuevo | Poner(factor, nameof(FactorRiesgoUpcm.Detalle), nota.Texto, columna, mensajes);

        // Otros factores: cada hoja mensual puede agregar alguno.
        var texto = (string)valor;
        if (factor.Detalle is not null && Catalogo.Normalizar(factor.Detalle).Contains(Catalogo.Normalizar(texto)))
            return nuevo;
        var detalle = factor.Detalle is null ? texto : $"{factor.Detalle}; {texto}";
        if (detalle.Length > 500)
        {
            mensajes.Add(new Mensaje(columna.Clave, $"{columna.Titulo}: no se agregó porque el texto es demasiado largo.", false));
            return nuevo;
        }
        factor.Detalle = detalle;
        return true;
    }

    private static bool CargarSaludFamiliar(PacientePrograma vinculo, Hoja hoja, Identidad persona,
        Dictionary<string, object> datos, List<Mensaje> mensajes)
    {
        var cambios = vinculo.RegistroSaludFamiliar is null;
        var registro = vinculo.RegistroSaludFamiliar ??= new RegistroSaludFamiliar();
        if (persona.Id is not null)
            cambios |= Poner(registro, nameof(RegistroSaludFamiliar.NumeroPacienteOrigen), persona.Id, hoja.PorClave("id")!, mensajes);
        foreach (var columna in Columnas(hoja, Destino.Registro, datos))
            cambios |= Poner(registro, columna.Propiedad, datos[columna.Clave], columna, mensajes);

        foreach (var columna in Columnas(hoja, Destino.Gasto, datos))
        {
            // Los importados no tienen fecha. Los que se carguen de a uno con fecha son otros gastos.
            var gasto = registro.Gastos.FirstOrDefault(g => g.Categoria == columna.Propiedad && g.Fecha is null);
            if (gasto is null)
            {
                registro.Gastos.Add(gasto = new GastoSaludFamiliar { Categoria = columna.Propiedad });
                cambios = true;
            }
            cambios |= datos[columna.Clave] is Nota nota
                ? Poner(gasto, nameof(GastoSaludFamiliar.Observaciones), nota.Texto, columna, mensajes)
                : Poner(gasto, nameof(GastoSaludFamiliar.Importe), datos[columna.Clave], columna, mensajes);
        }
        return cambios;
    }

    /// <summary>Convierte las celdas con dato. Las que tienen un error no quedan en el resultado.</summary>
    private Dictionary<string, object> Convertir(Hoja hoja, Dictionary<string, string> valores, List<Mensaje> mensajes)
    {
        var datos = new Dictionary<string, object>();
        foreach (var columna in hoja.Columnas)
        {
            if (columna.Clave == "dni" || Texto(valores, columna.Clave) is not { } texto)
                continue;
            (object? valor, string? error) = columna.Tipo switch
            {
                TipoDato.Fecha => Par(Valores.Fecha(texto, columna.Futura)),
                TipoDato.SiNo => Par(Valores.SiNo(texto)),
                TipoDato.Entero or TipoDato.Decimal => Par(Valores.Numero(texto, columna)),
                TipoDato.Respuesta => (Valores.Respuesta(texto), null),
                TipoDato.Factor => Valores.SiNo(texto).Valor is { } presente ? (presente, null) : (new Nota(texto), null),
                // "En proceso" se guarda como observación. Si tiene números, puede ser un importe mal escrito.
                TipoDato.Importe => texto.Any(char.IsDigit) ? Par(Valores.Numero(texto, columna)) : (new Nota(texto), null),
                _ => (columna.Clave == "sexo" ? Valores.Sexo(texto) : texto, (string?)null)
            };

            // "3 veces por semana" no son minutos, pero el dato sirve: va a las observaciones.
            if (columna.Clave == "actividad" && error is not null)
            {
                var nota = $"{columna.Titulo}: {texto}";
                datos["observaciones"] = Texto(valores, "observaciones") is { } otras ? $"{otras}. {nota}" : nota;
                mensajes.Add(new Mensaje(columna.Clave, $"{columna.Titulo}: no es un número. Se guarda el texto en las observaciones.", false));
                continue;
            }
            // Ya se completó con la actividad física, que está antes en la lista.
            if (columna.Clave == "observaciones" && datos.ContainsKey("observaciones"))
                continue;

            if (error is null && (valor as string ?? (valor as Nota)?.Texto) is { } largo && largo.Length > Maximo(hoja, columna))
                error = $"tiene más de {Maximo(hoja, columna)} letras";
            if (error is not null)
                mensajes.Add(new Mensaje(columna.Clave, $"{columna.Titulo}: {error}.", true));
            else
                datos[columna.Clave] = valor!;

            if (error is null && valor is Nota)
                mensajes.Add(new Mensaje(columna.Clave, columna.Tipo == TipoDato.Importe
                    ? $"{columna.Titulo}: no es un importe. Se guarda el texto, sin sumar ningún gasto."
                    : $"{columna.Titulo}: no es Sí ni No. Se guarda el texto como detalle.", false));
        }
        return datos;

        static (object?, string?) Par<T>((T? Valor, string? Error) resultado) where T : struct => (resultado.Valor, resultado.Error);
    }

    private int Maximo(Hoja hoja, Columna columna)
    {
        var (tipo, propiedad) = columna.Destino switch
        {
            Destino.Paciente => (typeof(Paciente), columna.Propiedad),
            Destino.Registro => (hoja.Tipo == TipoHoja.SaludFamiliar ? typeof(RegistroSaludFamiliar) : typeof(RegistroUpcm), columna.Propiedad),
            Destino.Factor => (typeof(FactorRiesgoUpcm), nameof(FactorRiesgoUpcm.Detalle)),
            Destino.Atencion => (typeof(AtencionUpcm), columna.Propiedad),
            Destino.Seguimiento => (typeof(SeguimientoUpcm), columna.Propiedad),
            Destino.Gasto => (typeof(GastoSaludFamiliar), nameof(GastoSaludFamiliar.Observaciones)),
            _ => columna.Clave switch
            {
                "nombre" or "apellido" or "nombreCompleto" => (typeof(Paciente), nameof(Paciente.Nombre)),
                "id" => (typeof(RegistroUpcm), nameof(RegistroUpcm.IdPacienteOrigen)),
                "derivaciones" => (typeof(AtencionUpcm), nameof(AtencionUpcm.DerivacionesOtorgadas)),
                _ => (typeof(AtencionUpcm), nameof(AtencionUpcm.Observaciones))
            }
        };
        return db.Model.FindEntityType(tipo)!.FindProperty(propiedad)!.GetMaxLength() ?? 10_000;
    }

    /// <summary>Completa el dato si falta. Si ya había otro, lo conserva y avisa. Devuelve si hubo un cambio.</summary>
    private static bool Poner(object entidad, string propiedad, object valor, Columna columna, List<Mensaje> mensajes)
    {
        var info = entidad.GetType().GetProperty(propiedad)!;
        var actual = info.GetValue(entidad);
        var nuevo = Convert.ChangeType(valor, Nullable.GetUnderlyingType(info.PropertyType) ?? info.PropertyType);
        if (actual is null)
        {
            info.SetValue(entidad, nuevo);
            return true;
        }
        var iguales = actual is string texto ? Catalogo.Normalizar(texto) == Catalogo.Normalizar((string)nuevo) : actual.Equals(nuevo);
        if (!iguales && !columna.SinAviso)
            mensajes.Add(new Mensaje(columna.Clave, $"{columna.Titulo}: ya había otro valor cargado, y se conserva.", false));
        return false;
    }

    private static IEnumerable<Columna> Columnas(Hoja hoja, Destino destino, Dictionary<string, object> datos) =>
        hoja.Columnas.Where(c => c.Destino == destino && datos.ContainsKey(c.Clave));

    private static string? Texto(Dictionary<string, string> valores, string clave) => Valores.Limpiar(valores.GetValueOrDefault(clave));
    private static string NombreDe(Paciente paciente) => $"{paciente.Nombre} {paciente.Apellido}";
}
