using System.Security.Claims;
using ISSUNNE.Api.Auth;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;

namespace ISSUNNE.Api.Controllers;

[ApiController]
[Route("api/[controller]")]
public class AuthController(
    UserManager<Usuario> userManager,
    SignInManager<Usuario> signInManager,
    TokenService tokenService) : ControllerBase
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
            return Unauthorized(new { mensaje = CredencialesInvalidas });

        // lockoutOnFailure: tras varios intentos fallidos la cuenta se bloquea temporalmente.
        var resultado = await signInManager.CheckPasswordSignInAsync(usuario, request.Password, lockoutOnFailure: true);
        if (resultado.IsLockedOut)
            return Unauthorized(new { mensaje = "La cuenta está bloqueada temporalmente por intentos fallidos. Probá más tarde." });
        if (!resultado.Succeeded)
            return Unauthorized(new { mensaje = CredencialesInvalidas });
        if (!usuario.Activo)
            return Unauthorized(new { mensaje = "El usuario está desactivado. Consultá con un administrador." });

        var roles = await userManager.GetRolesAsync(usuario);
        var (token, expira) = tokenService.CrearToken(usuario, roles);
        return Ok(new LoginResponse(token, expira, Mapear(usuario, roles)));
    }

    /// <summary>Datos del usuario que inició sesión.</summary>
    [HttpGet("yo")]
    [Authorize]
    public async Task<ActionResult<UsuarioResponse>> Yo()
    {
        var usuario = await userManager.FindByIdAsync(User.FindFirstValue("sub") ?? string.Empty);
        if (usuario is null || !usuario.Activo)
            return Unauthorized();
        return Ok(Mapear(usuario, await userManager.GetRolesAsync(usuario)));
    }

    internal static UsuarioResponse Mapear(Usuario u, IEnumerable<string> roles) =>
        new(u.Id, u.Nombre, u.Email ?? string.Empty, u.Activo, roles.Order().ToList());
}
