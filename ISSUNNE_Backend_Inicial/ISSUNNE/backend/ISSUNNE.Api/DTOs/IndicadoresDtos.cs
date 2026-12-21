namespace ISSUNNE.Api.DTOs;

/// <summary>
/// Cantidades ya sumadas por sede y mes, para los gráficos. No incluye datos que identifiquen a los pacientes.
/// Mes: "2026-08", o null si no se conoce la fecha.
/// </summary>
public record IndicadoresResponse(IReadOnlyList<GastosDelMes> Gastos, IReadOnlyList<AtencionesDelMes> Atenciones,
    IReadOnlyList<CancelacionesDelMes> Cancelaciones, IReadOnlyList<PacientesEnMeta> Metas);

/// <param name="MesDelRegistro">True: el gasto no tiene fecha y se ubicó en el mes en que se registró el paciente.</param>
/// <param name="Cantidad">Todos los gastos, también los que no tienen importe.</param>
/// <param name="SinImporte">Los que todavía no tienen un importe (por ejemplo, "en proceso"): no suman en pesos.</param>
public record GastosDelMes(string Sede, string? Mes, bool MesDelRegistro, string Estudio, decimal Importe, int Cantidad, int SinImporte);

public record AtencionesDelMes(string Sede, string? Mes, int Atendidas, int Canceladas);

/// <summary>Cuántos pacientes activos de UPCM cumplen una meta, según su última medición. No depende del mes.</summary>
/// <param name="SinMedicion">Los que nunca se midieron: no se sabe si la cumplen.</param>
public record PacientesEnMeta(string Sede, string Codigo, string Nombre, string Objetivo, int Cumplen, int NoCumplen, int SinMedicion);

/// <param name="Tipo">El motivo se escribe con texto libre: el tipo lo deduce el sistema.</param>
/// <param name="Textos">Los motivos tal como se cargaron, para controlar la clasificación.</param>
public record CancelacionesDelMes(string Sede, string? Mes, string Tipo, int Cantidad, IReadOnlyList<string> Textos);
