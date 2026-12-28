using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Planillas;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Mvc;
using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>
/// Ficha de un paciente: los datos con los que ingresó a cada programa, sus atenciones, sus gastos y sus derivaciones.
/// Cada usuario ve y modifica solo lo de sus sedes. Lo de otra sede responde 404, sin decir que existe.
/// </summary>
[ApiController]
[Route("api/pacientes/{pacienteId:long}/ficha")]
[Authorize(Roles = Roles.CualquierSede)]
public class FichasController(IssunneDbContext db) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<FichaResponse>> Obtener(long pacienteId, CancellationToken cancellationToken)
    {
        var vinculos = await Vinculos(pacienteId).AsNoTracking()
            .OrderBy(v => v.ProgramaId).ThenBy(v => v.SedeId).ToListAsync(cancellationToken);
        if (vinculos.Count == 0)
            return NotFound(new { mensaje = "No se encontró el paciente." });
        await db.RegistrarConsultaAsync("CONSULTA", "Pacientes", pacienteId.ToString(), null, cancellationToken);
        var sedes = vinculos.Select(v => v.Sede.Codigo).Distinct().ToList();
        var metas = await db.ValoresDeMetasAsync(sedes, cancellationToken);
        var tipos = await db.TiposDeGastoAsync(sedes, cancellationToken);
        var p = vinculos[0].Paciente;
        return Ok(new FichaResponse(p.PacienteId, p.DNI, p.DNIValidado, p.Nombre, p.Apellido, p.FechaNacimiento,
            p.Sexo, p.Telefono, p.Email, p.ObservacionesIdentidad,
            vinculos.Select(v => Ficha.Leer(v, metas.GetValueOrDefault(v.Sede.Codigo) ?? [], IssunneDbContext.TiposDel(tipos, v))).ToList()));
    }

    /// <summary>Datos de ingreso y factores de riesgo de UPCM, o registro de Salud Familiar.</summary>
    [HttpPut("{vinculoId:long}/registro")]
    public async Task<ActionResult<ProgramaFichaResponse>> GuardarRegistro(
        long pacienteId, long vinculoId, GuardarValoresRequest request, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        var errores = Ficha.GuardarRegistro(db.Model, vinculo, request.Valores);
        if (errores.Count == 0 && vinculo.FechaIngreso > vinculo.FechaEgreso)
            errores[vinculo.RegistroUpcm is not null ? "fechaIngreso" : "fechaRegistro"] = "No puede ser posterior a la fecha de la baja.";
        // El importador reconoce a las personas sin DNI por el ID: no se puede repetir en la sede y el programa.
        var id = vinculo.RegistroUpcm?.IdPacienteOrigen ?? vinculo.RegistroSaludFamiliar?.NumeroPacienteOrigen;
        if (errores.Count == 0 && request.Valores.ContainsKey("id") && id is not null && await db.PacienteProgramas.AnyAsync(v =>
                v.PacienteProgramaId != vinculoId && v.SedeId == vinculo.SedeId && v.ProgramaId == vinculo.ProgramaId
                && (v.RegistroUpcm!.IdPacienteOrigen == id || v.RegistroSaludFamiliar!.NumeroPacienteOrigen == id), cancellationToken))
            errores["id"] = "Ese ID ya lo tiene otro paciente de la sede.";
        return errores.Count > 0 ? ConErrores(errores) : await Guardar(vinculo, cancellationToken);
    }

    [HttpPost("{vinculoId:long}/atenciones")]
    public Task<ActionResult<ProgramaFichaResponse>> CrearAtencion(
        long pacienteId, long vinculoId, GuardarValoresRequest request, CancellationToken cancellationToken) =>
        GuardarAtencion(pacienteId, vinculoId, null, request, cancellationToken);

    /// <summary>En los dos programas. También sirve para pasar una atención a turno cancelado, o al revés.</summary>
    [HttpPut("{vinculoId:long}/atenciones/{atencionId}")]
    public Task<ActionResult<ProgramaFichaResponse>> ModificarAtencion(
        long pacienteId, long vinculoId, string atencionId, GuardarValoresRequest request, CancellationToken cancellationToken) =>
        GuardarAtencion(pacienteId, vinculoId, atencionId, request, cancellationToken);

    private async Task<ActionResult<ProgramaFichaResponse>> GuardarAtencion(
        long pacienteId, long vinculoId, string? atencionId, GuardarValoresRequest request, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        if (vinculo.Programa.Codigo == Catalogo.HojaSaludFamiliar.Programa)
        {
            AtencionSaludFamiliar? atencion = null;
            if (atencionId is not null && (atencion = BuscarAtencionSF(vinculo, atencionId)) is null)
                return NotFound(new { mensaje = "No se encontró la atención." });
            var erroresSF = Ficha.GuardarAtencionSF(db.Model,
                vinculo.RegistroSaludFamiliar ??= new RegistroSaludFamiliar { FechaRegistro = vinculo.FechaIngreso }, atencion, request.Valores);
            return erroresSF.Count > 0 ? ConErrores(erroresSF) : await Guardar(vinculo, cancellationToken);
        }
        Visita? visita = null;
        if (atencionId is not null && (visita = BuscarVisita(vinculo, atencionId)) is null)
            return NotFound(new { mensaje = "No se encontró la atención." });

        var (errores, _) = Ficha.GuardarVisita(db.Model, vinculo.RegistroUpcm ??= new RegistroUpcm { FechaIngreso = vinculo.FechaIngreso }, visita, request.Valores);
        return errores.Count > 0 ? ConErrores(errores) : await Guardar(vinculo, cancellationToken);
    }

    /// <summary>Para las cargadas por error. Los datos borrados quedan en la auditoría.</summary>
    [HttpDelete("{vinculoId:long}/atenciones/{atencionId}")]
    public async Task<ActionResult<ProgramaFichaResponse>> BorrarAtencion(
        long pacienteId, long vinculoId, string atencionId, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        if (BuscarAtencionSF(vinculo, atencionId) is { } consulta)
        {
            db.Remove(consulta);
            return await Guardar(vinculo, cancellationToken);
        }
        if (BuscarVisita(vinculo, atencionId) is not { } visita)
            return NotFound(new { mensaje = "No se encontró la atención." });
        if (visita.Atencion is not null) db.Remove(visita.Atencion);
        if (visita.Seguimiento is not null) db.Remove(visita.Seguimiento);
        return await Guardar(vinculo, cancellationToken);
    }

    [HttpPost("{vinculoId:long}/gastos")]
    public Task<ActionResult<ProgramaFichaResponse>> CrearGasto(
        long pacienteId, long vinculoId, GuardarGastoRequest request, CancellationToken cancellationToken) =>
        GuardarGasto(pacienteId, vinculoId, null, request, cancellationToken);

    [HttpPut("{vinculoId:long}/gastos/{gastoId:long}")]
    public Task<ActionResult<ProgramaFichaResponse>> ModificarGasto(
        long pacienteId, long vinculoId, long gastoId, GuardarGastoRequest request, CancellationToken cancellationToken) =>
        GuardarGasto(pacienteId, vinculoId, gastoId, request, cancellationToken);

    private async Task<ActionResult<ProgramaFichaResponse>> GuardarGasto(
        long pacienteId, long vinculoId, long? gastoId, GuardarGastoRequest request, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        var gasto = Ficha.GastosDe(vinculo).FirstOrDefault(g => g.GastoId == gastoId);
        if (gastoId is not null && gasto is null)
            return NotFound(new { mensaje = "No se encontró el gasto." });

        // Un gasto ya cargado puede conservar un tipo que se dejó de usar; uno nuevo, no.
        var tipos = IssunneDbContext.TiposDel(await db.TiposDeGastoAsync([vinculo.Sede.Codigo], cancellationToken), vinculo);
        var observaciones = Valores.Limpiar(request.Observaciones);
        var errores = new Dictionary<string, string>();
        if (!tipos.Any(t => t.Codigo == request.Categoria && (t.Activo || gasto?.Categoria == request.Categoria)))
            errores["categoria"] = "Elegí un estudio o una atención de la lista.";
        if (request.Fecha is null && (gasto is null || gasto.Fecha is not null))
            errores["fecha"] = "Indicá la fecha.";
        else if (request.Fecha is { } fecha && (fecha.Date > DateTime.Today || fecha.Year < 1900))
            errores["fecha"] = "La fecha no es válida o es posterior a hoy.";
        if (request.Importe is null && observaciones is null)
            errores["importe"] = "Indicá el importe. Si todavía no se conoce, aclaralo en las observaciones.";
        if (errores.Count > 0)
            return ConErrores(errores);

        if (gasto is null && vinculo.Programa.Codigo == Catalogo.HojaSaludFamiliar.Programa)
            (vinculo.RegistroSaludFamiliar ??= new RegistroSaludFamiliar { FechaRegistro = vinculo.FechaIngreso }).Gastos.Add((GastoSaludFamiliar)(gasto = new GastoSaludFamiliar()));
        else if (gasto is null)
            (vinculo.RegistroUpcm ??= new RegistroUpcm { FechaIngreso = vinculo.FechaIngreso }).Gastos.Add((GastoUpcm)(gasto = new GastoUpcm()));
        gasto.Fecha = request.Fecha?.Date;
        gasto.Categoria = request.Categoria;
        gasto.Importe = request.Importe is { } importe ? decimal.Round(importe, 2, MidpointRounding.AwayFromZero) : null;
        gasto.Observaciones = observaciones;
        return await Guardar(vinculo, cancellationToken);
    }

    [HttpDelete("{vinculoId:long}/gastos/{gastoId:long}")]
    public async Task<ActionResult<ProgramaFichaResponse>> BorrarGasto(
        long pacienteId, long vinculoId, long gastoId, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        if (Ficha.GastosDe(vinculo).FirstOrDefault(g => g.GastoId == gastoId) is not { } gasto)
            return NotFound(new { mensaje = "No se encontró el gasto." });
        db.Remove(gasto);
        return await Guardar(vinculo, cancellationToken);
    }

    /// <summary>En los dos programas.</summary>
    [HttpPost("{vinculoId:long}/derivaciones")]
    public Task<ActionResult<ProgramaFichaResponse>> CrearDerivacion(
        long pacienteId, long vinculoId, GuardarDerivacionRequest request, CancellationToken cancellationToken) =>
        GuardarDerivacion(pacienteId, vinculoId, null, request, cancellationToken);

    /// <summary>También para indicar si asistió, o cambiar el día del turno.</summary>
    [HttpPut("{vinculoId:long}/derivaciones/{derivacionId:long}")]
    public Task<ActionResult<ProgramaFichaResponse>> ModificarDerivacion(
        long pacienteId, long vinculoId, long derivacionId, GuardarDerivacionRequest request, CancellationToken cancellationToken) =>
        GuardarDerivacion(pacienteId, vinculoId, derivacionId, request, cancellationToken);

    private async Task<ActionResult<ProgramaFichaResponse>> GuardarDerivacion(
        long pacienteId, long vinculoId, long? derivacionId, GuardarDerivacionRequest request, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        var derivacion = vinculo.Derivaciones.FirstOrDefault(d => d.DerivacionId == derivacionId);
        if (derivacionId is not null && derivacion is null)
            return NotFound(new { mensaje = "No se encontró la derivación." });

        var profesion = Valores.Limpiar(request.Profesion);
        var fecha = request.FechaTurno?.Date;
        var errores = new Dictionary<string, string>();
        if (profesion is null)
            errores["profesion"] = "Indicá a quién se deriva.";
        if (fecha is null)
            errores["fechaTurno"] = "Indicá la fecha del turno.";
        else if (fecha.Value.Year < 1900 || fecha > DateTime.Today.AddYears(5))
            errores["fechaTurno"] = "La fecha tiene un año incorrecto.";
        else if (request.Asistio is not null && fecha > DateTime.Today)
            errores["asistio"] = "El turno todavía no pasó: no se puede indicar si asistió.";
        else if (profesion is not null && vinculo.Derivaciones.Any(d => d != derivacion && d.FechaTurno == fecha
                     && Catalogo.Normalizar(d.Profesion) == Catalogo.Normalizar(profesion)))
            errores["fechaTurno"] = "Ya hay una derivación igual para ese día.";
        if (errores.Count > 0)
            return ConErrores(errores);

        if (derivacion is null)
            vinculo.Derivaciones.Add(derivacion = new Derivacion());
        derivacion.Profesion = profesion!;
        derivacion.FechaTurno = fecha!.Value;
        derivacion.Asistio = request.Asistio;
        return await Guardar(vinculo, cancellationToken);
    }

    [HttpDelete("{vinculoId:long}/derivaciones/{derivacionId:long}")]
    public async Task<ActionResult<ProgramaFichaResponse>> BorrarDerivacion(
        long pacienteId, long vinculoId, long derivacionId, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        if (vinculo.Derivaciones.FirstOrDefault(d => d.DerivacionId == derivacionId) is not { } derivacion)
            return NotFound(new { mensaje = "No se encontró la derivación." });
        db.Remove(derivacion);
        return await Guardar(vinculo, cancellationToken);
    }

    /// <summary>
    /// Solo en Salud Familiar: si tiene familiares que también son afiliados de ISSUNNE, y quiénes son. Reemplaza la lista
    /// entera; los que siguen con el mismo DNI conservan su registro.
    /// </summary>
    [HttpPut("{vinculoId:long}/familiares")]
    public async Task<ActionResult<ProgramaFichaResponse>> GuardarFamiliares(
        long pacienteId, long vinculoId, GuardarFamiliaresRequest request, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        if (vinculo.Programa.Codigo != Catalogo.HojaSaludFamiliar.Programa)
            return BadRequest(new { mensaje = "Los familiares afiliados se cargan solo en Salud Familiar." });

        var errores = new Dictionary<string, string>();
        var lista = new List<(string Nombre, string Dni)>();
        for (var i = 0; i < request.Lista.Count; i++)
        {
            var nombre = Valores.Limpiar(request.Lista[i].NombreCompleto);
            var (dni, error) = Valores.Dni(Valores.Limpiar(request.Lista[i].DNI));
            if (nombre is null)
                errores[$"lista[{i}].nombreCompleto"] = "Indicá el nombre completo.";
            if (dni is null)
                errores[$"lista[{i}].dni"] = error is null ? "Indicá el DNI." : $"El DNI {error}.";
            else if (lista.Any(f => f.Dni == dni))
                errores[$"lista[{i}].dni"] = "Ese DNI ya está en la lista.";
            else if (dni == vinculo.Paciente.DNI)
                errores[$"lista[{i}].dni"] = "Es el DNI del paciente.";
            if (nombre is not null && dni is not null)
                lista.Add((nombre, dni));
        }
        if (request.Posee == true && request.Lista.Count == 0)
            errores["posee"] = "Indicá al menos un familiar, o respondé que no.";
        else if (request.Posee != true && request.Lista.Count > 0)
            errores["posee"] = "Para cargar familiares, respondé que sí.";
        if (errores.Count > 0)
            return ConErrores(errores);

        var registro = vinculo.RegistroSaludFamiliar ??= new RegistroSaludFamiliar { FechaRegistro = vinculo.FechaIngreso };
        registro.PoseeFamiliaresAfiliados = request.Posee;
        foreach (var sobra in registro.Familiares.Where(f => lista.All(n => n.Dni != f.DNI)).ToList())
            db.Remove(sobra);
        foreach (var (nombre, dni) in lista)
            if (registro.Familiares.FirstOrDefault(f => f.DNI == dni) is { } actual)
                actual.NombreCompleto = nombre;
            else
                registro.Familiares.Add(new FamiliarSaludFamiliar { NombreCompleto = nombre, DNI = dni });
        return await Guardar(vinculo, cancellationToken);
    }

    /// <summary>
    /// Solo en UPCM: meta de HbA1c propia del paciente, que reemplaza la de la sede en la ficha, en los gráficos y en
    /// cuándo toca repetirla. Con el valor vacío se borra y vuelve a valer la de la sede.
    /// </summary>
    [HttpPut("{vinculoId:long}/meta-hba1c")]
    public async Task<ActionResult<ProgramaFichaResponse>> GuardarMetaHbA1c(
        long pacienteId, long vinculoId, GuardarMetaHbA1cRequest request, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        if (vinculo.Programa.Codigo == Catalogo.HojaSaludFamiliar.Programa)
            return BadRequest(new { mensaje = "La meta de HbA1c es solo de UPCM." });

        // Entre los mismos valores que la meta de la sede.
        var columna = Metas.Todas.Single(m => m.Codigo == Metas.HbA1c).Limites[0].Columna;
        var minimo = Math.Max(1, columna.Minimo);
        var motivo = Valores.Limpiar(request.Motivo);
        var errores = new Dictionary<string, string>();
        if (request.Valor is { } valor)
        {
            if (valor < minimo || valor > columna.Maximo)
                errores["valor"] = $"Tiene que estar entre {Valores.Mostrar(minimo)} y {Valores.Mostrar(columna.Maximo)} %.";
            if (motivo is null)
                errores["motivo"] = "Indicá por qué tiene otra meta: la edad, otras enfermedades, el riesgo de hipoglucemia...";
        }
        else if (motivo is not null)
            errores["valor"] = "Indicá la meta. Para volver a la de la sede, dejá vacíos la meta y el motivo.";
        if (errores.Count > 0)
            return ConErrores(errores);

        var registro = vinculo.RegistroUpcm ??= new RegistroUpcm { FechaIngreso = vinculo.FechaIngreso };
        registro.MetaHbA1c = request.Valor is { } meta ? decimal.Round(meta, 2, MidpointRounding.AwayFromZero) : null;
        registro.MotivoMetaHbA1c = registro.MetaHbA1c is null ? null : motivo;
        return await Guardar(vinculo, cancellationToken);
    }

    /// <summary>El paciente dejó el programa en esa sede. No borra nada. También corrige la fecha o el motivo.</summary>
    [HttpPut("{vinculoId:long}/baja")]
    public async Task<ActionResult<ProgramaFichaResponse>> DarDeBaja(
        long pacienteId, long vinculoId, GuardarBajaRequest request, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        var fecha = request.Fecha?.Date;
        var motivo = Valores.Limpiar(request.Motivo);
        var errores = new Dictionary<string, string>();
        if (fecha is null)
            errores["fecha"] = "Indicá la fecha de la baja.";
        else if (fecha > DateTime.Today)
            errores["fecha"] = "La fecha no puede ser posterior a hoy.";
        else if (fecha.Value.Year < 1900)
            errores["fecha"] = "La fecha tiene un año incorrecto.";
        else if (fecha < vinculo.FechaIngreso)
            errores["fecha"] = $"No puede ser anterior al ingreso ({vinculo.FechaIngreso:dd'/'MM'/'yyyy}).";
        if (motivo is null)
            errores["motivo"] = "Indicá el motivo.";
        if (errores.Count > 0)
            return ConErrores(errores);

        vinculo.Estado = PacientePrograma.DeBaja;
        vinculo.FechaEgreso = fecha;
        vinculo.Observaciones = motivo;
        return await Guardar(vinculo, cancellationToken);
    }

    /// <summary>El paciente volvió, o la baja fue un error. La fecha y el motivo que tenía quedan en la auditoría.</summary>
    [HttpDelete("{vinculoId:long}/baja")]
    public async Task<ActionResult<ProgramaFichaResponse>> Reactivar(long pacienteId, long vinculoId, CancellationToken cancellationToken)
    {
        if (await Buscar(pacienteId, vinculoId, cancellationToken) is not { } vinculo)
            return SinPrograma();
        vinculo.Estado = PacientePrograma.Activo;
        vinculo.FechaEgreso = null;
        vinculo.Observaciones = null;
        return await Guardar(vinculo, cancellationToken);
    }

    private IQueryable<PacientePrograma> Vinculos(long pacienteId)
    {
        var sedes = Roles.SedesDe(User).ToList();
        return db.PacienteProgramas.Where(v => v.PacienteId == pacienteId && sedes.Contains(v.Sede.Codigo))
            .Include(v => v.Paciente).Include(v => v.Programa).Include(v => v.Sede)
            .Include(v => v.RegistroUpcm!.Factores)
            .Include(v => v.RegistroUpcm!.Atenciones)
            .Include(v => v.RegistroUpcm!.Seguimientos)
            .Include(v => v.RegistroUpcm!.Gastos)
            .Include(v => v.RegistroSaludFamiliar!.Gastos)
            .Include(v => v.RegistroSaludFamiliar!.Atenciones)
            .Include(v => v.RegistroSaludFamiliar!.Familiares)
            .Include(v => v.Derivaciones)
            .AsSplitQuery();
    }

    private Task<PacientePrograma?> Buscar(long pacienteId, long vinculoId, CancellationToken cancellationToken) =>
        Vinculos(pacienteId).FirstOrDefaultAsync(v => v.PacienteProgramaId == vinculoId, cancellationToken);

    private static AtencionSaludFamiliar? BuscarAtencionSF(PacientePrograma vinculo, string id) =>
        vinculo.RegistroSaludFamiliar?.Atenciones.FirstOrDefault(a => Ficha.IdDe(a) == id);

    private static Visita? BuscarVisita(PacientePrograma vinculo, string id) =>
        vinculo.RegistroUpcm is null ? null : Visita.De(vinculo.RegistroUpcm).FirstOrDefault(v => v.Id == id);

    private async Task<ActionResult<ProgramaFichaResponse>> Guardar(PacientePrograma vinculo, CancellationToken cancellationToken)
    {
        try
        {
            await db.SaveChangesAsync(cancellationToken);
        }
        catch (DbUpdateException ex) when (ex is DbUpdateConcurrencyException || ex.InnerException is SqlException { Number: 2601 or 2627 })
        {
            return Conflict(new { mensaje = "Otra persona cambió estos datos al mismo tiempo. Actualizá la ficha y volvé a intentarlo." });
        }
        var sede = vinculo.Sede.Codigo;
        var metas = await db.ValoresDeMetasAsync([sede], cancellationToken);
        var tipos = await db.TiposDeGastoAsync([sede], cancellationToken);
        return Ok(Ficha.Leer(vinculo, metas.GetValueOrDefault(sede) ?? [], IssunneDbContext.TiposDel(tipos, vinculo)));
    }

    private NotFoundObjectResult SinPrograma() => NotFound(new { mensaje = "No se encontró el paciente en ese programa." });

    private BadRequestObjectResult ConErrores(Dictionary<string, string> errores) =>
        BadRequest(new { mensaje = "Hay datos para corregir.", errores });
}
