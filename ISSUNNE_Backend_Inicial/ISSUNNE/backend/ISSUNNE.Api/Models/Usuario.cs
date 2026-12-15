using Microsoft.AspNetCore.Identity;

namespace ISSUNNE.Api.Models;

/// <summary>
/// Usuario del sistema. Se guarda en la tabla dbo.Usuarios (clave UsuarioId),
/// que Identity extiende con sus columnas de contraseña, bloqueo, etc.
/// </summary>
public class Usuario : IdentityUser<long>
{
    public string Nombre { get; set; } = string.Empty;
    public bool Activo { get; set; } = true;
    /// <summary>La contraseña la puso otra persona (alta o restablecimiento) y el usuario todavía no la cambió.</summary>
    public bool DebeCambiarPassword { get; set; }
    public DateTime FechaAlta { get; set; }
}
