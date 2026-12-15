namespace ISSUNNE.Api.DTOs;

public record ProgramaPacienteResponse(string Codigo, string Nombre, string Sede, string Estado, DateTime? FechaIngreso);
public record PacienteResponse(long PacienteId, string? DNI, bool DNIValidado, string Nombre, string? Apellido,
    DateTime? FechaNacimiento, string? Sexo, string? Telefono, string? Email,
    IReadOnlyList<ProgramaPacienteResponse> Programas);
