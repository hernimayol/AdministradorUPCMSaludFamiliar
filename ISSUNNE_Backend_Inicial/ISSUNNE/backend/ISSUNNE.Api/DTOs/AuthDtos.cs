using System.ComponentModel.DataAnnotations;

namespace ISSUNNE.Api.DTOs;

public class LoginRequest
{
    [Required, EmailAddress] public string Email { get; set; } = string.Empty;
    [Required] public string Password { get; set; } = string.Empty;
}

public record LoginResponse(string Token, DateTime Expira, UsuarioResponse Usuario);

public record UsuarioResponse(
    long UsuarioId,
    string Nombre,
    string Email,
    bool Activo,
    bool DebeCambiarPassword,
    IReadOnlyList<string> Roles);

public class CrearUsuarioRequest
{
    [Required, StringLength(160, MinimumLength = 2)] public string Nombre { get; set; } = string.Empty;
    [Required, EmailAddress, StringLength(254)] public string Email { get; set; } = string.Empty;
    /// <summary>Contraseña inicial. Mínimo 10 caracteres, con mayúscula, minúscula, número y símbolo.</summary>
    [Required] public string Password { get; set; } = string.Empty;
    [MinLength(1, ErrorMessage = "Indicá al menos un rol.")]
    public List<string> Roles { get; set; } = new();
}

public class CambiarRolesRequest
{
    [MinLength(1, ErrorMessage = "Indicá al menos un rol.")]
    public List<string> Roles { get; set; } = new();
}

public class CambiarPasswordRequest
{
    [Required(ErrorMessage = "Indicá la contraseña actual.")]
    public string PasswordActual { get; set; } = string.Empty;
    /// <summary>Mínimo 10 caracteres, con mayúscula, minúscula, número y símbolo.</summary>
    [Required(ErrorMessage = "Indicá la contraseña nueva.")]
    public string PasswordNueva { get; set; } = string.Empty;
}

public class RestablecerPasswordRequest
{
    /// <summary>Mínimo 10 caracteres, con mayúscula, minúscula, número y símbolo.</summary>
    [Required(ErrorMessage = "Indicá la contraseña nueva.")]
    public string PasswordNueva { get; set; } = string.Empty;
}

public class CambiarEstadoRequest
{
    public bool Activo { get; set; }
}
