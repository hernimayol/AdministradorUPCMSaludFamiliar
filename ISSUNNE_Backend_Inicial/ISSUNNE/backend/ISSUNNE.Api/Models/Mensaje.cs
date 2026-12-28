namespace ISSUNNE.Api.Models;

/// <summary>
/// Un mensaje de la conversación de una sede con los administradores generales. No se audita: no se modifica ni se
/// borra, y él mismo dice quién lo escribió y cuándo.
/// </summary>
public class Mensaje
{
    public long MensajeId { get; set; }
    /// <summary>La conversación: hay una por sede.</summary>
    public short SedeId { get; set; }
    public long UsuarioId { get; set; }
    /// <summary>En UTC.</summary>
    public DateTime Fecha { get; set; }
    public string Texto { get; set; } = string.Empty;
}

/// <summary>Hasta qué mensaje leyó un usuario en la conversación de una sede.</summary>
public class MensajeLeido
{
    public long UsuarioId { get; set; }
    public short SedeId { get; set; }
    public long UltimoMensajeId { get; set; }
}
