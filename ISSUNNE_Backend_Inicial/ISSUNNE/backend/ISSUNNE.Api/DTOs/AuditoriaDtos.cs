namespace ISSUNNE.Api.DTOs;

/// <param name="Siguiente">Para pedir los registros anteriores, en "antesDe". Null si no hay más.</param>
public record AuditoriaResponse(IReadOnlyList<RegistroAuditoriaResponse> Registros, long? Siguiente);

/// <param name="Fecha">En UTC.</param>
/// <param name="Usuario">Null si lo hizo el sistema, sin una sesión iniciada.</param>
/// <param name="Accion">ALTA, MODIFICACION, BAJA, CONSULTA, BUSQUEDA o EXPORTACION.</param>
/// <param name="Que">"Datos personales", "Atención de UPCM"...</param>
/// <param name="Sobre">El paciente, el usuario, la meta o el archivo.</param>
/// <param name="PacienteId">Para abrir su ficha.</param>
public record RegistroAuditoriaResponse(long Id, DateTime Fecha, string? Usuario, string Accion, string Que, string? Sobre,
    long? PacienteId, string? Sede, IReadOnlyList<DatoAuditadoResponse> Datos);

/// <param name="Antes">Null en un alta, o si estaba vacío.</param>
/// <param name="Despues">Null en una baja, o si quedó vacío.</param>
public record DatoAuditadoResponse(string Dato, string? Antes, string? Despues);

public record UsuarioAuditoriaResponse(long UsuarioId, string Nombre);
