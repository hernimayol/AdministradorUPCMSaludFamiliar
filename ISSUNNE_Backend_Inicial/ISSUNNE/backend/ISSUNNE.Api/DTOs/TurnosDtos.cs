namespace ISSUNNE.Api.DTOs;

/// <summary>Un turno cargado que todavía no pasó.</summary>
/// <param name="Tipo">CONTROL_UPCM (el próximo control de UPCM), PROXIMO_TURNO_SF (el de Salud Familiar) o DERIVACION.</param>
/// <param name="Id">"U", "F" o "D" y el número del control, la atención o la derivación.</param>
/// <param name="Programa">El del vínculo: UPCM o SALUD_FAMILIAR.</param>
/// <param name="Profesion">Solo en las derivaciones: "Nutrición", "Psicología"...</param>
public record TurnoResponse(string Tipo, string Id, long PacienteId, string Nombre, string? Apellido, string? DNI, string Sede,
    string Programa, string? Profesion, DateTime Fecha);

/// <summary>Un paciente de UPCM con 2 atenciones o más que en la última no tiene cargado el próximo control.</summary>
/// <param name="Atenciones">Qué número de atención fue la última (2ª, 3ª...).</param>
public record SinProximoControlResponse(long PacienteId, string Nombre, string? Apellido, string? DNI, string Sede,
    int Atenciones, DateTime? UltimaAtencion);

/// <param name="Proximos">De hoy en adelante, del más cercano al más lejano.</param>
public record TurnosResponse(IReadOnlyList<TurnoResponse> Proximos, IReadOnlyList<SinProximoControlResponse> SinProximoControl);
