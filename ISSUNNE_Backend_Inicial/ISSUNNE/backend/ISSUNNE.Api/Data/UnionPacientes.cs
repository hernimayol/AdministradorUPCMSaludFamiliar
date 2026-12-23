using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Data;

/// <summary>
/// Junta dos fichas de la misma persona. Queda la principal: recibe lo de la otra, que se borra. Si las dos tienen un
/// dato y no coincide, vale el de la principal; el otro se conserva solo en la auditoría.
/// Primero se arma todo lo que habría que hacer, para mostrarlo. No se cambia nada hasta llamar a <see cref="AplicarAsync"/>.
/// </summary>
public sealed class UnionPacientes
{
    private readonly IssunneDbContext _db;
    private readonly Paciente _principal;
    private readonly Paciente _otra;

    private readonly List<DatoDistintoResponse> _distintos = [];
    private readonly List<ProgramaUnidoResponse> _programas = [];
    private readonly List<Action> _cambios = [];
    /// <summary>De a una lista por vez: al borrar algo, la auditoría busca de qué paciente era en lo que lo contiene.</summary>
    private readonly List<object> _hijos = [], _registros = [], _vinculos = [];

    /// <summary>Por qué no se pueden unir. Null si se puede.</summary>
    public string? Impedimento { get; }
    public IReadOnlyList<DatoDistintoResponse> Distintos => _distintos;
    public IReadOnlyList<ProgramaUnidoResponse> Programas => _programas;

    /// <summary>Hay que pasar las dos fichas completas y con seguimiento de cambios: ver <see cref="Completas"/>.</summary>
    public UnionPacientes(IssunneDbContext db, Paciente principal, Paciente otra)
    {
        (_db, _principal, _otra) = (db, principal, otra);
        if (principal.DNIValidado && otra.DNIValidado)
            Impedimento = "Las dos fichas tienen un DNI validado, y son distintos: serían dos personas. Si uno está mal, corregilo o quitale la validación antes de unirlas.";
        CompararPersonas();
        foreach (var vinculo in otra.Programas.OrderBy(v => v.ProgramaId).ThenBy(v => v.SedeId))
            Planear(vinculo, principal.Programas.FirstOrDefault(v => v.ProgramaId == vinculo.ProgramaId && v.SedeId == vinculo.SedeId));
    }

    public static IQueryable<Paciente> Completas(IQueryable<Paciente> pacientes) => pacientes
        .Include(p => p.Programas).ThenInclude(v => v.Programa)
        .Include(p => p.Programas).ThenInclude(v => v.Sede)
        .Include(p => p.Programas).ThenInclude(v => v.Derivaciones)
        .Include(p => p.Programas).ThenInclude(v => v.RegistroUpcm!.Factores)
        .Include(p => p.Programas).ThenInclude(v => v.RegistroUpcm!.Atenciones)
        .Include(p => p.Programas).ThenInclude(v => v.RegistroUpcm!.Seguimientos)
        .Include(p => p.Programas).ThenInclude(v => v.RegistroUpcm!.Gastos)
        .Include(p => p.Programas).ThenInclude(v => v.RegistroSaludFamiliar!.Gastos)
        .Include(p => p.Programas).ThenInclude(v => v.RegistroSaludFamiliar!.Atenciones)
        .Include(p => p.Programas).ThenInclude(v => v.RegistroSaludFamiliar!.Familiares)
        .AsSplitQuery();

    /// <summary>Tiene que haber una transacción abierta desde antes de leer las fichas. La confirma quien llama.</summary>
    public async Task AplicarAsync(CancellationToken cancellationToken)
    {
        if (Impedimento is not null)
            throw new InvalidOperationException(Impedimento);
        var (idPrincipal, idOtra) = (_principal.PacienteId, _otra.PacienteId);
        var antes = Describir(_otra);
        // Antes de borrar la otra: son los datos que pasan a la principal.
        var personales = DatosPersonales();

        _cambios.ForEach(c => c());
        await _db.SaveChangesAsync(cancellationToken);
        await _db.FilasImportacion.Where(f => f.PacienteId == idOtra)
            .ExecuteUpdateAsync(s => s.SetProperty(f => f.PacienteId, idPrincipal), cancellationToken);
        foreach (var lista in new[] { _hijos, _registros, _vinculos, [_otra] })
        {
            _db.RemoveRange(lista);
            await _db.SaveChangesAsync(cancellationToken);
        }
        // Al final, porque el DNI validado no se puede repetir ni un momento.
        personales();
        await _db.SaveChangesAsync(cancellationToken);
        // Lo que se hizo con la otra ficha pasa a verse en la principal. El detalle de cada registro no se toca.
        await _db.Auditoria.Where(a => a.PacienteId == idOtra)
            .ExecuteUpdateAsync(s => s.SetProperty(a => a.PacienteId, idPrincipal), cancellationToken);
        await _db.RegistrarConsultaAsync("MODIFICACION", "Pacientes", idPrincipal.ToString(),
            new { FichaUnida = new { antes, despues = Describir(_principal) } }, cancellationToken);
    }

    // ---- Datos personales ----

    /// <summary>Si uno de los dos DNI está validado, es ese.</summary>
    private bool UsaDniDeLaOtra => _otra.DNI is not null && (_principal.DNI is null || (_otra.DNIValidado && !_principal.DNIValidado));

    private void CompararPersonas()
    {
        if (_principal.DNI is not null && _otra.DNI is not null && _principal.DNI != _otra.DNI)
            _distintos.Add(UsaDniDeLaOtra ? new("DNI", _otra.DNI, _principal.DNI) : new("DNI", _principal.DNI, _otra.DNI));
        foreach (var nombre in new[] { "Apellido", "Nombre", "FechaNacimiento", "Sexo", "Telefono", "Email" })
            Comparar(_principal, _otra, nombre);
    }

    private Action DatosPersonales()
    {
        var (dni, validado) = UsaDniDeLaOtra ? (_otra.DNI, _otra.DNIValidado) : (_principal.DNI, _principal.DNIValidado);
        var observaciones = new[] { _principal.ObservacionesIdentidad, _otra.ObservacionesIdentidad }.OfType<string>().Distinct().ToList();
        var juntas = string.Join(" / ", observaciones);
        var (apellido, nacimiento, sexo, telefono, email) = (_otra.Apellido, _otra.FechaNacimiento, _otra.Sexo, _otra.Telefono, _otra.Email);
        return () =>
        {
            (_principal.DNI, _principal.DNIValidado) = (dni, validado);
            _principal.Apellido ??= apellido;
            _principal.FechaNacimiento ??= nacimiento;
            _principal.Sexo ??= sexo;
            _principal.Telefono ??= telefono;
            _principal.Email ??= email;
            if (observaciones.Count > 0)
                _principal.ObservacionesIdentidad = juntas.Length <= 1000 ? juntas : observaciones[0];
        };
    }

    private static string Describir(Paciente p) =>
        (p.Apellido is null ? p.Nombre : $"{p.Apellido}, {p.Nombre}") + (p.DNI is null ? " (sin DNI)" : $" (DNI {p.DNI})");

    // ---- Programas ----

    private void Planear(PacientePrograma de, PacientePrograma? a)
    {
        var visitas = de.RegistroUpcm is null ? [] : Visita.De(de.RegistroUpcm);
        var gastos = Ficha.GastosDe(de).ToList();
        var consultas = de.RegistroSaludFamiliar?.Atenciones.ToList() ?? [];
        var derivaciones = de.Derivaciones.ToList();
        if (a is null)
        {
            // El programa pasa entero, con todo lo que tiene.
            Pasar(de, "PacienteId", _principal.PacienteId);
        }
        else
        {
            _vinculos.Add(de);
            UnirVinculos(de, a);
            UnirUpcm(de, a, visitas, gastos);
            UnirSaludFamiliar(de, a, gastos, consultas);
            foreach (var d in derivaciones)
            {
                // La base no admite dos turnos iguales el mismo día.
                var igual = a.Derivaciones.FirstOrDefault(x => x.FechaTurno == d.FechaTurno
                    && Catalogo.Normalizar(x.Profesion) == Catalogo.Normalizar(d.Profesion));
                if (igual is null)
                {
                    Pasar(d, "PacienteProgramaId", a.PacienteProgramaId);
                    continue;
                }
                _hijos.Add(d);
                var asistio = d.Asistio;
                _cambios.Add(() => igual.Asistio ??= asistio);
            }
        }
        var repetidos = visitas.Count(v => _hijos.Contains(v.Atencion ?? (object)v.Seguimiento!))
            + consultas.Count(_hijos.Contains) + gastos.Count(_hijos.Contains) + derivaciones.Count(_hijos.Contains);
        _programas.Add(new ProgramaUnidoResponse(de.Programa.Codigo, de.Sede.Codigo, a is not null,
            visitas.Count + consultas.Count, gastos.Count, derivaciones.Count, repetidos));
    }

    private void UnirVinculos(PacientePrograma de, PacientePrograma a)
    {
        var ingreso = Primera(de.FechaIngreso, a.FechaIngreso);
        // Si en una de las dos sigue activo, no dejó el programa. Si las dos están de baja, vale la última.
        var activo = de.Estado == PacientePrograma.Activo || a.Estado == PacientePrograma.Activo;
        var ultima = de.FechaEgreso > a.FechaEgreso || a.FechaEgreso is null ? de : a;
        var (estado, egreso, motivo) = activo ? (PacientePrograma.Activo, null, null) : (a.Estado, ultima.FechaEgreso, ultima.Observaciones);
        var codigo = de.CodigoOrigen;
        _cambios.Add(() =>
        {
            a.FechaIngreso = ingreso;
            (a.Estado, a.FechaEgreso, a.Observaciones) = (estado, egreso, motivo);
            a.CodigoOrigen ??= codigo;
        });
    }

    private void UnirUpcm(PacientePrograma de, PacientePrograma a, List<Visita> visitas, List<IGasto> gastos)
    {
        if (de.RegistroUpcm is not { } origen)
            return;
        if (a.RegistroUpcm is not { } destino)
        {
            Pasar(origen, "PacienteProgramaId", a.PacienteProgramaId);
            return;
        }
        _registros.Add(origen);
        UnirRegistros(origen, destino, nameof(RegistroUpcm.FechaIngreso));
        foreach (var factor in origen.Factores.ToList())
        {
            var igual = destino.Factores.FirstOrDefault(f => f.CodigoFactor == factor.CodigoFactor);
            if (igual is null)
            {
                Pasar(factor, "RegistroUPCMId", destino.RegistroUPCMId);
                continue;
            }
            _hijos.Add(factor);
            var (uno, otro) = (Texto(igual), Texto(factor));
            if (igual.Presente is null && igual.Detalle is null)
                _cambios.Add(() => (igual.Presente, igual.Detalle) = (factor.Presente, factor.Detalle));
            else if (otro is not null && uno != otro)
                _distintos.Add(new($"Factor de riesgo: {factor.CodigoFactor}", uno!, otro));
        }

        var propias = Visita.De(destino);
        foreach (var visita in visitas)
        {
            var repetida = propias.Any(p => Iguales(p.Atencion, visita.Atencion) && Iguales(p.Seguimiento, visita.Seguimiento));
            foreach (var parte in new object?[] { visita.Atencion, visita.Seguimiento }.OfType<object>())
                if (repetida)
                    _hijos.Add(parte);
                else
                    Pasar(parte, "RegistroUPCMId", destino.RegistroUPCMId);
        }
        foreach (var gasto in gastos)
            if (destino.Gastos.Any(g => Iguales(g, gasto)))
                _hijos.Add(gasto);
            else
                Pasar(gasto, "RegistroUPCMId", destino.RegistroUPCMId);

        static string? Texto(FactorRiesgoUpcm f) => (f.Presente, f.Detalle) switch
        {
            (null, var detalle) => detalle,
            (var presente, null) => presente.Value ? "Sí" : "No",
            var (presente, detalle) => $"{(presente.Value ? "Sí" : "No")}: {detalle}"
        };
    }

    private void UnirSaludFamiliar(PacientePrograma de, PacientePrograma a, List<IGasto> gastos, List<AtencionSaludFamiliar> consultas)
    {
        if (de.RegistroSaludFamiliar is not { } origen)
            return;
        if (a.RegistroSaludFamiliar is not { } destino)
        {
            Pasar(origen, "PacienteProgramaId", a.PacienteProgramaId);
            return;
        }
        _registros.Add(origen);
        UnirRegistros(origen, destino, nameof(RegistroSaludFamiliar.FechaRegistro));
        foreach (var gasto in gastos)
            if (destino.Gastos.Any(g => Iguales(g, gasto)))
                _hijos.Add(gasto);
            else
                Pasar(gasto, "RegistroSFId", destino.RegistroSFId);
        // La base no admite dos el mismo día: si son distintas, queda la de la ficha que se conserva y se avisa.
        foreach (var consulta in consultas)
        {
            var mismoDia = destino.Atenciones.FirstOrDefault(x => x.FechaAtencion == consulta.FechaAtencion);
            if (mismoDia is null)
            {
                Pasar(consulta, "RegistroSFId", destino.RegistroSFId);
                continue;
            }
            _hijos.Add(consulta);
            if (!Iguales(mismoDia, consulta))
                _distintos.Add(new($"Atención de Salud Familiar del {consulta.FechaAtencion:dd'/'MM'/'yyyy}",
                    Resumen(mismoDia), Resumen(consulta)));
        }
        foreach (var familiar in origen.Familiares.ToList())
        {
            var mismo = destino.Familiares.FirstOrDefault(x => x.DNI == familiar.DNI);
            if (mismo is null)
            {
                Pasar(familiar, "RegistroSFId", destino.RegistroSFId);
                continue;
            }
            _hijos.Add(familiar);
            if (mismo.NombreCompleto != familiar.NombreCompleto)
                _distintos.Add(new($"Familiar con DNI {familiar.DNI}", mismo.NombreCompleto, familiar.NombreCompleto));
        }
        // Si tenía familiares, la respuesta es sí aunque la otra ficha dijera que no.
        if (origen.Familiares.Count > 0 && destino.PoseeFamiliaresAfiliados != true)
        {
            _cambios.Add(() => destino.PoseeFamiliaresAfiliados = true);
            _distintos.RemoveAll(d => d.Dato == LectorAuditoria.Columna("RegistroSaludFamiliar", nameof(RegistroSaludFamiliar.PoseeFamiliaresAfiliados)));
        }

        static string Resumen(AtencionSaludFamiliar x) => x.TurnoCancelado
            ? $"Turno cancelado: {x.MotivoAusenciaCancelacion}"
            : x.MotivoConsulta ?? x.MedicoAtendio ?? "Atención sin motivo cargado";
    }

    /// <summary>Completa los datos de ingreso que falten. La fecha es la más antigua.</summary>
    private void UnirRegistros(object origen, object destino, string fecha)
    {
        foreach (var nombre in Propiedades(destino))
        {
            var (suyo, propio) = (Valor(origen, nombre), Valor(destino, nombre));
            var queda = nombre == fecha ? Primera((DateTime?)suyo, (DateTime?)propio) : propio ?? suyo;
            if (!Equals(queda, propio))
                _cambios.Add(() => _db.Entry(destino).Property(nombre).CurrentValue = queda);
            if (nombre != fecha)
                Comparar(destino, origen, nombre);
        }
    }

    // ---- Comunes ----

    private void Comparar(object principal, object otra, string nombre)
    {
        var (queda, seDescarta) = (Valor(principal, nombre), Valor(otra, nombre));
        if (queda is null || seDescarta is null || Equals(queda, seDescarta))
            return;
        _distintos.Add(new(LectorAuditoria.Columna(_db.Entry(principal).Metadata.GetTableName()!, nombre),
            LectorAuditoria.Mostrar(queda) ?? "", LectorAuditoria.Mostrar(seDescarta) ?? ""));
    }

    private void Pasar(object dato, string clave, long nuevo) =>
        _cambios.Add(() => _db.Entry(dato).Property(clave).CurrentValue = nuevo);

    /// <summary>Tienen los mismos datos, aunque vengan de filas distintas de una planilla.</summary>
    private bool Iguales(object? uno, object? otro) =>
        uno is null || otro is null ? uno == otro : Propiedades(uno).All(p => Equals(Valor(uno, p), Valor(otro, p)));

    private IEnumerable<string> Propiedades(object dato) => _db.Entry(dato).Metadata.GetProperties()
        .Where(p => !p.IsPrimaryKey() && !p.IsForeignKey() && p.Name is not ("FuenteHoja" or "FilaOrigen")).Select(p => p.Name);

    private object? Valor(object dato, string nombre) => _db.Entry(dato).Property(nombre).CurrentValue;

    private static DateTime? Primera(DateTime? una, DateTime? otra) => una is null || otra < una ? otra : una;
}
