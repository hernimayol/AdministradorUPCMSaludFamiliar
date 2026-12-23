namespace ISSUNNE.Api.DTOs;

/// <summary>
/// Cantidades ya sumadas por sede y mes, para los gráficos. No incluye datos que identifiquen a los pacientes.
/// Mes: "2026-08", o null si no se conoce la fecha.
/// </summary>
public record IndicadoresResponse(IReadOnlyList<GastosDelMes> Gastos, IReadOnlyList<AtencionesDelMes> Atenciones,
    IReadOnlyList<CancelacionesDelMes> Cancelaciones, IReadOnlyList<PacientesEnMeta> Metas,
    IReadOnlyList<MovimientosDelMes> Movimientos, IReadOnlyList<DerivacionesDelMes> Derivaciones);

/// <param name="MesDelRegistro">True: el gasto no tiene fecha y se ubicó en el mes en que se registró el paciente.</param>
/// <param name="Cantidad">Todos los gastos, también los que no tienen importe.</param>
/// <param name="SinImporte">Los que todavía no tienen un importe (por ejemplo, "en proceso"): no suman en pesos.</param>
/// <param name="Programa">UPCM o SALUD_FAMILIAR.</param>
/// <param name="Clase">ESTUDIO o ATENCION (con un profesional).</param>
/// <param name="Estudio">El nombre del estudio o de la atención.</param>
public record GastosDelMes(string Sede, string Programa, string? Mes, bool MesDelRegistro, string Clase, string Estudio,
    decimal Importe, int Cantidad, int SinImporte);

/// <param name="Programa">UPCM o SALUD_FAMILIAR.</param>
public record AtencionesDelMes(string Sede, string Programa, string? Mes, int Atendidas, int Canceladas);

/// <summary>Cuántos pacientes empezaron un programa, y cuántos lo dejaron, cada mes.</summary>
/// <param name="Programa">Código: UPCM o SALUD_FAMILIAR.</param>
/// <param name="Ingresos">Por la fecha de ingreso al programa. También cuenta a los que después se dieron de baja.</param>
/// <param name="Bajas">Por la fecha de la baja. Solo los que siguen de baja: si volvieron, no cuentan.</param>
public record MovimientosDelMes(string Sede, string Programa, string? Mes, int Ingresos, int Bajas);

/// <summary>Turnos con otros profesionales, por el mes del turno.</summary>
/// <param name="Profesion">Escrita como la mayoría de las veces: "nutricion" y "Nutrición" son la misma.</param>
/// <param name="SinDato">Todavía no se cargó si fue: también los turnos que aún no llegaron.</param>
/// <param name="Programa">El que derivó: UPCM o SALUD_FAMILIAR.</param>
public record DerivacionesDelMes(string Sede, string Programa, string? Mes, string Profesion, int Asistieron, int Faltaron, int SinDato);

/// <summary>Cuántos pacientes activos de UPCM cumplen una meta, según su última medición. No depende del mes.</summary>
/// <param name="SinMedicion">Los que nunca se midieron: no se sabe si la cumplen.</param>
public record PacientesEnMeta(string Sede, string Codigo, string Nombre, string Objetivo, int Cumplen, int NoCumplen, int SinMedicion);

/// <param name="Tipo">El motivo se escribe con texto libre: el tipo lo deduce el sistema.</param>
/// <param name="Textos">Los motivos tal como se cargaron, para controlar la clasificación.</param>
public record CancelacionesDelMes(string Sede, string Programa, string? Mes, string Tipo, int Cantidad, IReadOnlyList<string> Textos);
