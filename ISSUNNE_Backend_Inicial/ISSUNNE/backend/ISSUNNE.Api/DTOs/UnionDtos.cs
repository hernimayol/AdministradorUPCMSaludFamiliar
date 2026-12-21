namespace ISSUNNE.Api.DTOs;

/// <param name="Impedimento">Por qué no se pueden unir. Null si se puede.</param>
/// <param name="Distintos">Los datos que tienen las dos y no coinciden.</param>
/// <param name="Programas">Lo que pasa de la ficha que se borra a la que queda.</param>
public record UnionResponse(string? Impedimento, IReadOnlyList<DatoDistintoResponse> Distintos, IReadOnlyList<ProgramaUnidoResponse> Programas);

public record DatoDistintoResponse(string Dato, string Queda, string SeDescarta);

/// <param name="SeJunta">True: las dos fichas están en el programa y la sede. False: el programa pasa entero.</param>
/// <param name="Atenciones">Incluye los turnos cancelados.</param>
/// <param name="Repetidos">Atenciones, gastos y derivaciones que ya están en la ficha que queda: no se duplican.</param>
public record ProgramaUnidoResponse(string Codigo, string Sede, bool SeJunta, int Atenciones, int Gastos, int Derivaciones, int Repetidos);
