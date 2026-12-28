using System.Security.Claims;
using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using ISSUNNE.Api.Monitoreo;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ISSUNNE.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<Usuario> userManager,
    SignInManager<Usuario> signInManager,
    TokenService tokenService,
    Avisos avisos,
    ILogger<AuthController> logger) : ControllerBase
{
    private const string CredencialesInvalidas = "Email o contraseña incorrectos.";

    /// <summary>Inicia sesión y devuelve un token JWT para enviar en el encabezado Authorization: Bearer.</summary>
    [HttpPost("login")]
    [AllowAnonymous]
    public async Task<ActionResult<LoginResponse>> Login(LoginRequest request)
    {
        var usuario = await userManager.FindByEmailAsync(request.Email.Trim());
        // Mismo mensaje si el email no existe o la contraseña es incorrecta: no revela qué emails están registrados.
        if (usuario is null)
        {
            // Sin el email: puede ser el de una persona que se equivocó al escribirlo.
            logger.LogWarning("Intento de inicio de sesión con un email que no está registrado.");
            return Unauthorized(new { mensaje = CredencialesInvalidas });
        }

        // lockoutOnFailure: tras varios intentos fallidos la cuenta se bloquea temporalmente.
        var resultado = await ComprobarAsync(usuario, request.Password);
        if (resultado.IsLockedOut)
        {
            logger.LogWarning("Intento de inicio de sesión del usuario {UsuarioId}, que tiene la cuenta bloqueada.", usuario.Id);
            return Unauthorized(new { mensaje = "La cuenta está bloqueada temporalmente por intentos fallidos. Probá más tarde." });
        }
        if (!resultado.Succeeded)
        {
            logger.LogWarning("Contraseña incorrecta del usuario {UsuarioId}.", usuario.Id);
            return Unauthorized(new { mensaje = CredencialesInvalidas });
        }
        if (!usuario.Activo)
        {
            logger.LogWarning("Intento de inicio de sesión del usuario {UsuarioId}, que está desactivado.", usuario.Id);
            return Unauthorized(new { mensaje = "El usuario está desactivado. Consultá con un administrador." });
        }

        logger.LogInformation("Inició sesión el usuario {UsuarioId}.", usuario.Id);
        var roles = await userManager.GetRolesAsync(usuario);
        var (token, expira) = tokenService.CrearToken(usuario, roles);
        return Ok(new LoginResponse(token, expira, Mapear(usuario, roles)));
    }

    /// <summary>Datos del usuario que inició sesión.</summary>
    [HttpGet("yo")]
    [Authorize]
    [PermitirPasswordPendiente]
    public async Task<ActionResult<UsuarioResponse>> Yo()
    {
        var usuario = await userManager.FindByIdAsync(User.FindFirstValue("sub") ?? string.Empty);
        if (usuario is null || !usuario.Activo)
            return Unauthorized();
        return Ok(Mapear(usuario, await userManager.GetRolesAsync(usuario)));
    }

    /// <summary>
    /// Cambia la contraseña del usuario que inició sesión. Cierra sus otras sesiones y
    /// devuelve un token nuevo para seguir en esta.
    /// </summary>
    [HttpPut("password")]
    [Authorize]
    [PermitirPasswordPendiente]
    public async Task<ActionResult<LoginResponse>> CambiarPassword(CambiarPasswordRequest request)
    {
        var usuario = await userManager.FindByIdAsync(User.FindFirstValue("sub") ?? string.Empty);
        if (usuario is null)
            return Unauthorized();

        // Cuenta los intentos fallidos igual que el login: con una sesión ajena abierta no se puede
        // adivinar la contraseña. Responde 400 y no 401, porque la sesión sigue siendo válida.
        var actual = await ComprobarAsync(usuario, request.PasswordActual);
        if (actual.IsLockedOut)
            return BadRequest(new { mensaje = "La cuenta está bloqueada temporalmente por intentos fallidos. Probá más tarde." });
        if (!actual.Succeeded)
            return BadRequest(new { mensaje = "La contraseña actual no es correcta." });
        if (request.PasswordNueva == request.PasswordActual)
            return BadRequest(new { mensaje = "La contraseña nueva tiene que ser distinta de la actual." });

        // Renueva el sello de seguridad, y con eso invalida todos los tokens anteriores.
        // La marca se guarda en la misma operación, y solo si la contraseña nueva es válida.
        usuario.DebeCambiarPassword = false;
        var resultado = await userManager.ChangePasswordAsync(usuario, request.PasswordActual, request.PasswordNueva);
        if (!resultado.Succeeded)
            return BadRequest(new
            {
                mensaje = "La contraseña nueva no cumple los requisitos.",
                errores = resultado.Errors.Select(e => e.Description)
            });

        var roles = await userManager.GetRolesAsync(usuario);
        var (token, expira) = tokenService.CrearToken(usuario, roles);
        return Ok(new LoginResponse(token, expira, Mapear(usuario, roles)));
    }

    /// <summary>
    /// Comprueba la contraseña y cuenta los intentos fallidos. Si con este intento la cuenta quedó bloqueada, avisa al
    /// administrador general; si ya estaba bloqueada, no avisa de nuevo.
    /// </summary>
    private async Task<Microsoft.AspNetCore.Identity.SignInResult> ComprobarAsync(Usuario usuario, string password)
    {
        var yaBloqueada = await userManager.IsLockedOutAsync(usuario);
        var resultado = await signInManager.CheckPasswordSignInAsync(usuario, password, lockoutOnFailure: true);
        if (resultado.IsLockedOut && !yaBloqueada)
        {
            logger.LogWarning("Se bloqueó la cuenta del usuario {UsuarioId} por intentos fallidos.", usuario.Id);
            try
            {
                await avisos.CuentaBloqueadaAsync(usuario, CancellationToken.None);
            }
            catch (Exception e)
            {
                logger.LogError(Errores.ParaRegistrar(e), "No se pudo avisar que se bloqueó la cuenta {Id}.", usuario.Id);
            }
        }
        return resultado;
    }

    internal static UsuarioResponse Mapear(Usuario u, IEnumerable<string> roles) =>
        new(u.Id, u.Nombre, u.Email ?? string.Empty, u.Activo, u.DebeCambiarPassword, roles.Order().ToList());
}
