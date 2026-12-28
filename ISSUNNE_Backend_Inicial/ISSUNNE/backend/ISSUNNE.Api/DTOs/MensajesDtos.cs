namespace ISSUNNE.Api.DTOs;

/// <param name="Fecha">En UTC.</param>
/// <param name="DeGeneral">Lo escribió un administrador general.</param>
/// <param name="Propio">Lo escribió el usuario que pregunta.</param>
public record MensajeResponse(long Id, DateTime Fecha, long UsuarioId, string Autor, bool DeGeneral, bool Propio, string Texto);

/// <summary>Una conversación, con su último mensaje y cuántos hay sin leer.</summary>
/// <param name="Sede">CORRIENTES o CHACO.</param>
public record ConversacionResponse(string Sede, string Nombre, int NoLeidos, MensajeResponse? Ultimo);

/// <param name="NoLeidos">De todas las conversaciones del usuario.</param>
public record MensajesResponse(int NoLeidos, IReadOnlyList<ConversacionResponse> Conversaciones);

/// <param name="Mensajes">Del más viejo al más nuevo.</param>
/// <param name="Anteriores">Para pedir los anteriores con antesDe; null si no hay más.</param>
public record ConversacionDetalleResponse(string Sede, string Nombre, IReadOnlyList<MensajeResponse> Mensajes, long? Anteriores);

public record EnviarMensajeRequest(string? Texto);
