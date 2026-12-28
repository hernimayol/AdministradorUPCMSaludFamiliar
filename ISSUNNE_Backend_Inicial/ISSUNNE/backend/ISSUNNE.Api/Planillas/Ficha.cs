using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using Microsoft.EntityFrameworkCore.Metadata;

namespace ISSUNNE.Api.Planillas;

/// <summary>
/// La ficha de un paciente, con las mismas columnas que las planillas: una columna nueva en <see cref="Catalogo"/>
/// aparece también acá. A diferencia de la importación, la carga a mano sí reemplaza los datos que ya había.
/// </summary>
public static class Ficha
{
    private static readonly HashSet<string> DePersona = ["dni", "nombre", "apellido", "nombreCompleto"];

    private static IEnumerable<Columna> DelRegistro(Hoja hoja) => hoja.Columnas.Where(c => c.EnPlanilla
        && (c.Destino is Destino.Registro or Destino.Factor || c.Clave == "id"));
    private static IEnumerable<Columna> DeLaVisita => Catalogo.HojaSeguimientoUpcm.Columnas.Where(c => c.EnPlanilla
        && c.Clave != "id" && !DePersona.Contains(c.Clave));

    // ---- Lectura ----

    /// <param name="metas">El valor de cada meta de UPCM en la sede del vínculo, por código.</param>
    /// <param name="tipos">Los tipos de gasto de la sede y el programa del vínculo, en orden.</param>
    public static ProgramaFichaResponse Leer(PacientePrograma vinculo, IReadOnlyDictionary<string, decimal> metas, IReadOnlyList<TipoGasto> tipos)
    {
        var hoja = HojaDe(vinculo);
        var registro = (object?)vinculo.RegistroUpcm ?? vinculo.RegistroSaludFamiliar;
        var talla = vinculo.RegistroUpcm?.TallaInicialM;
        var visitas = vinculo.RegistroUpcm is null ? [] : Visita.De(vinculo.RegistroUpcm);
        var consultas = AtencionesSF(vinculo.RegistroSaludFamiliar);
        var atenciones = hoja.Tipo == TipoHoja.SaludFamiliar
            ? consultas.Select(c => new AtencionResponse(IdDe(c.Atencion), c.Orden, c.Atencion.FechaAtencion, c.Atencion.TurnoCancelado,
                Datos(Catalogo.HojaAtencionSaludFamiliar.Columnas, col => Leer(c.Atencion, col.Propiedad)), null)).ToList()
            : visitas.Select(v => new AtencionResponse(v.Id, v.Orden, v.Fecha, v.Cancelada,
                Datos(DeLaVisita, c => Exportador.Valor(vinculo, registro, v, c)), Imc(v.Seguimiento?.PesoKg, talla))).ToList();
        var ultimaOrden = hoja.Tipo == TipoHoja.SaludFamiliar ? consultas.Max(c => c.Orden) : visitas.Max(v => v.Orden);
        var porCodigo = tipos.ToDictionary(t => t.Codigo);
        var gastos = GastosDe(vinculo).OrderBy(g => g.Fecha ?? DateTime.MaxValue).ThenBy(g => g.GastoId)
            .Select(g => new GastoResponse(g.GastoId, g.Fecha, g.Categoria, g.Importe, g.Observaciones,
                porCodigo.GetValueOrDefault(g.Categoria)?.Nombre ?? NombreDeGasto(g.Categoria),
                porCodigo.GetValueOrDefault(g.Categoria)?.Clase ?? TipoGasto.Estudio)).ToList();
        var usados = gastos.Select(g => g.Categoria).ToHashSet();

        return new ProgramaFichaResponse(vinculo.PacienteProgramaId, vinculo.Programa.Codigo, vinculo.Programa.Nombre, vinculo.Sede.Codigo,
            vinculo.Estado, vinculo.FechaIngreso,
            Datos(DelRegistro(hoja), c => c.Destino == Destino.Factor ? Factor(vinculo.RegistroUpcm, c) : Exportador.Valor(vinculo, registro, null, c)),
            Imc(vinculo.RegistroUpcm?.PesoInicialKg, talla),
            ultimaOrden ?? 0, atenciones.Count(a => !a.Cancelada), atenciones.Count(a => a.Cancelada), atenciones,
            gastos, gastos.Sum(g => g.Importe ?? 0),
            hoja.Tipo == TipoHoja.SaludFamiliar ? [] : Metas.Evaluar(vinculo.RegistroUpcm, metas),
            vinculo.Derivaciones.OrderBy(d => d.FechaTurno).ThenBy(d => d.DerivacionId)
                .Select(d => new DerivacionResponse(d.DerivacionId, d.Profesion, d.FechaTurno, d.Asistio)).ToList(),
            vinculo.Estado == PacientePrograma.DeBaja ? new BajaResponse(vinculo.FechaEgreso, vinculo.Observaciones) : null,
            tipos.Where(t => t.Activo || usados.Contains(t.Codigo)).Select(t => new TipoGastoResponse(t.Codigo, t.Nombre, t.Clase, t.Activo)).ToList(),
            hoja.Tipo != TipoHoja.SaludFamiliar ? null : new FamiliaresResponse(vinculo.RegistroSaludFamiliar?.PoseeFamiliaresAfiliados,
                (vinculo.RegistroSaludFamiliar?.Familiares ?? []).OrderBy(f => f.NombreCompleto).ThenBy(f => f.FamiliarId)
                .Select(f => new FamiliarResponse(f.FamiliarId, f.NombreCompleto, f.DNI)).ToList()),
            hoja.Tipo == TipoHoja.SaludFamiliar || !metas.TryGetValue(Metas.HbA1c, out var metaSede) ? null
                : ControlHbA1c.Evaluar(vinculo.RegistroUpcm, metaSede, vinculo.Estado == PacientePrograma.DeBaja, DateTime.Today));
    }

    /// <summary>Las consultas de Salud Familiar por fecha. Los turnos cancelados no tienen número.</summary>
    public static List<(AtencionSaludFamiliar Atencion, int? Orden)> AtencionesSF(RegistroSaludFamiliar? registro)
    {
        var orden = 0;
        return (registro?.Atenciones ?? []).OrderBy(a => a.FechaAtencion).ThenBy(a => a.AtencionSFId)
            .Select(a => (a, a.TurnoCancelado ? null : (int?)++orden)).ToList();
    }

    public static string IdDe(AtencionSaludFamiliar atencion) => $"F{atencion.AtencionSFId}";

    private static object? Leer(object entidad, string propiedad) => entidad.GetType().GetProperty(propiedad)!.GetValue(entidad);

    /// <summary>Los gastos del vínculo, del programa que sea.</summary>
    public static IEnumerable<IGasto> GastosDe(PacientePrograma vinculo) =>
        (IEnumerable<IGasto>?)vinculo.RegistroUpcm?.Gastos ?? vinculo.RegistroSaludFamiliar?.Gastos ?? [];

    /// <summary>Las fechas y los Sí/No salen como texto, con el mismo formato con el que se envían al guardar.</summary>
    private static Dictionary<string, object> Datos(IEnumerable<Columna> columnas, Func<Columna, object?> leer) => columnas
        .Select(c => (c.Clave, Valor: leer(c) switch { DateTime f => f.ToString("yyyy-MM-dd"), bool b => b ? "Sí" : "No", var otro => otro }))
        .Where(d => d.Valor is not null).ToDictionary(d => d.Clave, d => d.Valor!);

    /// <summary>Puede tener respuesta y detalle: "Sí: controlada con medicación".</summary>
    private static string? Factor(RegistroUpcm? registro, Columna columna)
    {
        var factor = registro?.Factores.FirstOrDefault(f => f.CodigoFactor == columna.Propiedad);
        var respuesta = factor?.Presente is { } presente ? (presente ? "Sí" : "No") : null;
        return respuesta is not null && factor!.Detalle is not null ? $"{respuesta}: {factor.Detalle}" : respuesta ?? factor?.Detalle;
    }

    private static decimal? Imc(decimal? peso, decimal? talla) =>
        peso is null || talla is null or 0 ? null : decimal.Round(peso.Value / (talla.Value * talla.Value), 1, MidpointRounding.AwayFromZero);

    /// <param name="atencion">Null para cargar una nueva.</param>
    public static Dictionary<string, string> GuardarAtencionSF(
        IModel modelo, RegistroSaludFamiliar registro, AtencionSaludFamiliar? atencion, Dictionary<string, string?> valores)
    {
        var hoja = Catalogo.HojaAtencionSaludFamiliar;
        var (datos, errores) = Convertir(modelo, hoja, hoja.Columnas, valores);
        if (errores.Count > 0) return errores;

        // Lo que no se envía queda como estaba.
        object? Final(string clave) => datos.Where(d => d.Columna.Clave == clave).Select(d => (object?[])[d.Valor]).FirstOrDefault() is { } enviado
            ? enviado[0] : atencion is null ? null : Leer(atencion, hoja.PorClave(clave)!.Propiedad);
        var fecha = (DateTime?)Final("fecha");
        var cancelada = Final("cancelado") is true;
        if (fecha is null)
            errores["fecha"] = "Indicá la fecha.";
        else if (registro.Atenciones.Any(a => a != atencion && a.FechaAtencion == fecha))
            errores["fecha"] = "El paciente ya tiene una atención o un turno cancelado en esa fecha.";
        if (cancelada && Final("motivoAusencia") is null)
            errores["motivoAusencia"] = "Indicá el motivo de la cancelación.";
        if (cancelada && new[] { "peso", "pas", "pad" }.Any(c => Final(c) is not null))
            errores["cancelado"] = "Un turno cancelado no puede tener mediciones.";
        if (Final("pas") is { } pas && Final("pad") is { } pad && Convert.ToDecimal(pad) >= Convert.ToDecimal(pas))
            errores["pad"] = "La diastólica tiene que ser menor que la sistólica.";
        if (Final("proximo") is DateTime proximo && fecha is not null && proximo <= fecha)
            errores["proximo"] = "Tiene que ser posterior a la fecha de la atención.";
        if (errores.Count > 0) return errores;

        if (atencion is null)
            registro.Atenciones.Add(atencion = new AtencionSaludFamiliar());
        atencion.FechaAtencion = fecha!.Value;
        atencion.TurnoCancelado = cancelada;
        foreach (var (columna, valor) in datos)
            if (columna.Clave is not ("fecha" or "cancelado"))
                Poner(atencion, columna.Propiedad, valor);
        return errores;
    }

    private static Hoja HojaDe(PacientePrograma vinculo) =>
        vinculo.Programa.Codigo == Catalogo.HojaSaludFamiliar.Programa ? Catalogo.HojaSaludFamiliar : Catalogo.HojaRegistroUpcm;

    // ---- Carga a mano. Devuelven los errores por dato: si hay alguno, no hay que guardar. ----

    public static Dictionary<string, string> GuardarRegistro(IModel modelo, PacientePrograma vinculo, Dictionary<string, string?> valores)
    {
        var hoja = HojaDe(vinculo);
        var (datos, errores) = Convertir(modelo, hoja, DelRegistro(hoja), valores);
        if (errores.Count > 0) return errores;

        object registro = hoja.Tipo == TipoHoja.SaludFamiliar
            ? vinculo.RegistroSaludFamiliar ??= new RegistroSaludFamiliar { FechaRegistro = vinculo.FechaIngreso }
            : vinculo.RegistroUpcm ??= new RegistroUpcm { FechaIngreso = vinculo.FechaIngreso };
        foreach (var (columna, valor) in datos)
        {
            if (columna.Destino == Destino.Factor)
                PonerFactor((RegistroUpcm)registro, columna, (string?)valor);
            else if (columna.Clave == "id")
                Poner(registro, registro is RegistroUpcm ? nameof(RegistroUpcm.IdPacienteOrigen) : nameof(RegistroSaludFamiliar.NumeroPacienteOrigen), valor);
            else
                Poner(registro, columna.Propiedad, valor);
            // El detalle del paciente muestra la fecha del vínculo: tienen que coincidir.
            if (columna.Clave is "fechaIngreso" or "fechaRegistro" && valor is DateTime fecha)
                vinculo.FechaIngreso = fecha;
        }
        return errores;
    }

    /// <param name="visita">Null para cargar una nueva.</param>
    public static (Dictionary<string, string> Errores, Visita? Visita) GuardarVisita(
        IModel modelo, RegistroUpcm registro, Visita? visita, Dictionary<string, string?> valores)
    {
        var (datos, errores) = Convertir(modelo, Catalogo.HojaSeguimientoUpcm, DeLaVisita, valores);
        if (errores.Count > 0) return (errores, null);

        // Lo que no se envía queda como estaba.
        object? Final(string clave, object? actual) =>
            datos.Where(d => d.Columna.Clave == clave).Select(d => (object?[])[d.Valor]).FirstOrDefault() is { } enviado ? enviado[0] : actual;
        var fecha = (DateTime?)Final("fecha", visita?.Fecha);
        var numero = Final("numero", (decimal?)visita?.Numero) is decimal n ? (short?)n : null;
        var cancelada = Final("cancelado", visita?.Cancelada) is true;
        var motivo = Final("motivoAusencia", visita?.Atencion?.MotivoAusenciaCancelacion);
        var conMediciones = DeLaVisita.Any(c => c.Destino == Destino.Seguimiento
            && Final(c.Clave, visita?.Seguimiento?.GetType().GetProperty(c.Propiedad)!.GetValue(visita.Seguimiento)) is not null);

        if (fecha is null)
            errores["fecha"] = "Indicá la fecha.";
        else if (Visita.De(registro).Any(v => v.Id != visita?.Id && v.Fecha == fecha && Visita.MismoNumero(v.Numero, numero)))
            errores["fecha"] = "El paciente ya tiene una atención o un turno cancelado en esa fecha.";
        if (cancelada && motivo is null)
            errores["motivoAusencia"] = "Indicá el motivo de la cancelación.";
        if (cancelada && conMediciones)
            errores["cancelado"] = "Un turno cancelado no puede tener mediciones.";
        // Con 0 la planilla indica un turno cancelado: al exportar e importar se contaría distinto.
        if (!cancelada && numero == 0)
            errores["numero"] = "El número de control 0 es para los turnos cancelados.";
        if (errores.Count > 0) return (errores, null);

        var atencion = visita?.Atencion;
        if (atencion is null)
            registro.Atenciones.Add(atencion = new AtencionUpcm());
        var seguimiento = visita?.Seguimiento;
        if (seguimiento is null && conMediciones)
            registro.Seguimientos.Add(seguimiento = new SeguimientoUpcm());

        // Antes de tocar nada: los dos textos se muestran juntos, y solo se reescriben si cambiaron.
        foreach (var (clave, enAtencion, enSeguimiento) in (ReadOnlySpan<(string, string, string)>)[
                     ("derivaciones", nameof(AtencionUpcm.DerivacionesOtorgadas), nameof(SeguimientoUpcm.Derivaciones)),
                     ("observaciones", nameof(AtencionUpcm.Observaciones), nameof(SeguimientoUpcm.Observaciones))])
        {
            var actual = visita is null ? null : Exportador.Valor(null!, registro, visita, Catalogo.HojaSeguimientoUpcm.PorClave(clave)!);
            var nuevo = Final(clave, actual);
            if (Equals(nuevo, actual)) continue;
            Poner(atencion, enAtencion, nuevo);
            if (seguimiento is not null) Poner(seguimiento, enSeguimiento, null);
        }

        atencion.FechaAtencion = fecha;
        atencion.NumeroAtencion = numero;
        atencion.TurnoCancelado = cancelada;
        if (seguimiento is not null)
        {
            seguimiento.FechaControl = fecha;
            seguimiento.NumeroControl = numero;
        }
        foreach (var (columna, valor) in datos)
            if (columna.Destino == Destino.Atencion)
                Poner(atencion, columna.Propiedad, valor);
            else if (columna.Destino == Destino.Seguimiento && seguimiento is not null)
                Poner(seguimiento, columna.Propiedad, valor);
        return (errores, new Visita(atencion, seguimiento));
    }

    private static (List<(Columna Columna, object? Valor)> Datos, Dictionary<string, string> Errores) Convertir(
        IModel modelo, Hoja hoja, IEnumerable<Columna> permitidas, Dictionary<string, string?> valores)
    {
        var columnas = permitidas.ToDictionary(c => c.Clave);
        var datos = new List<(Columna, object?)>();
        var errores = new Dictionary<string, string>();
        foreach (var (clave, escrito) in valores)
        {
            if (!columnas.TryGetValue(clave, out var columna))
            {
                errores[clave] = "Ese dato no existe en la ficha.";
                continue;
            }
            // En los textos se respetan los renglones.
            var texto = Valores.Limpiar(escrito) is null ? null : columna.Tipo == TipoDato.Texto ? escrito!.Trim() : Valores.Limpiar(escrito);
            if (texto is null)
            {
                datos.Add((columna, null));
                continue;
            }
            var (valor, error) = Conversor.Convertir(modelo, hoja, columna, texto);
            if (error is not null)
                errores[clave] = $"{columna.Titulo}: {error}.";
            else
                datos.Add((columna, columna.Destino == Destino.Factor ? texto : valor)); // el factor se separa al guardarlo
        }
        return (datos, errores);
    }

    private static void PonerFactor(RegistroUpcm registro, Columna columna, string? texto)
    {
        var factor = registro.Factores.FirstOrDefault(f => f.CodigoFactor == columna.Propiedad);
        if (factor is null)
        {
            if (texto is null) return;
            registro.Factores.Add(factor = new FactorRiesgoUpcm { CodigoFactor = columna.Propiedad });
        }
        bool? presente = null;
        if (texto is not null && columna.Tipo == TipoDato.Factor)
        {
            var partes = texto.Split(':', 2);
            presente = Valores.SiNo(partes[0]).Valor;
            if (presente is not null)
                texto = partes.Length == 2 ? Valores.Limpiar(partes[1]) : null;
        }
        factor.Presente = presente;
        factor.Detalle = texto;
    }

    private static void Poner(object entidad, string propiedad, object? valor)
    {
        var info = entidad.GetType().GetProperty(propiedad)!;
        info.SetValue(entidad, valor is null ? null : Convert.ChangeType(valor, Nullable.GetUnderlyingType(info.PropertyType) ?? info.PropertyType));
    }

    // ---- Columnas, para armar los formularios ----

    public static ColumnasFichaResponse Columnas() => new(
        Describir(DelRegistro(Catalogo.HojaRegistroUpcm)), Describir(DeLaVisita), Describir(DelRegistro(Catalogo.HojaSaludFamiliar)),
        Describir(Catalogo.HojaSaludFamiliar.Columnas.Where(c => c.Destino == Destino.Gasto)),
        Describir(Catalogo.HojaAtencionSaludFamiliar.Columnas)
            .Select(c => c.Clave is "peso" or "pas" or "pad" ? c with { Grupo = "MEDICION" } : c).ToList());


    /// <summary>"Laboratorio", sin el "($)" del encabezado de la planilla.</summary>
    public static string NombreDeGasto(string codigo) => Catalogo.HojaSaludFamiliar.Columnas
        .FirstOrDefault(c => c.Destino == Destino.Gasto && c.Propiedad == codigo)?.Titulo.Replace(" ($)", "") ?? codigo;

    private static List<ColumnaFichaResponse> Describir(IEnumerable<Columna> columnas) => columnas.Select(c =>
    {
        var numero = c.Tipo is TipoDato.Entero or TipoDato.Decimal or TipoDato.Importe;
        return new ColumnaFichaResponse(c.Clave, c.Titulo, c.Destino switch
            {
                Destino.Factor => "FACTOR",
                Destino.Seguimiento => "MEDICION",
                Destino.Gasto => "GASTO",
                Destino.Registro => "REGISTRO",
                _ => c.Clave == "id" ? "REGISTRO" : "ASISTENCIA"
            }, c.Tipo.ToString().ToUpperInvariant(), c.Opciones, numero ? c.Minimo : null, numero ? c.Maximo : null, c.Futura,
            c.Destino == Destino.Gasto ? c.Propiedad : null);
    }).ToList();
}
