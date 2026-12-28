using System.Security.Claims;
using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Data;
using ISSUNNE.Api.DTOs;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Controllers;

/// <summary>Gestión de usuarios. Solo para el rol ADMINISTRADOR.</summary>
[ApiController]
[Route("api/[controller]")]
[Authorize(Roles = Roles.Administrador)]
public class UsuariosController(UserManager<Usuario> userManager, AvisoAdministradores aviso, ILogger<UsuariosController> logger) : ControllerBase
{
    [HttpGet]
    public async Task<ActionResult<IReadOnlyList<UsuarioResponse>>> Listar()
    {
        var usuarios = await userManager.Users.AsNoTracking().OrderBy(u => u.Nombre).ToListAsync();
        var respuesta = new List<UsuarioResponse>(usuarios.Count);
        foreach (var u in usuarios)
            respuesta.Add(AuthController.Mapear(u, await userManager.GetRolesAsync(u)));
        return Ok(respuesta);
    }

    [HttpPost]
    public async Task<ActionResult<UsuarioResponse>> Crear(CrearUsuarioRequest request)
    {
        var roles = NormalizarRoles(request.Roles, out var error);
        if (error is not null)
            return BadRequest(new { mensaje = error });

        var usuario = new Usuario
        {
            Nombre = request.Nombre.Trim(),
            Email = request.Email.Trim(),
            UserName = request.Email.Trim(),
            Activo = true,
            DebeCambiarPassword = true, // la contraseña inicial la conoce el administrador
            FechaAlta = DateTime.UtcNow
        };

        var resultado = await userManager.CreateAsync(usuario, request.Password);
        if (!resultado.Succeeded)
            return ErroresIdentity(resultado);

        resultado = await userManager.AddToRolesAsync(usuario, roles);
        if (!resultado.Succeeded)
            return ErroresIdentity(resultado);

        await RevisarAdministradoresAsync();
        return CreatedAtAction(nameof(Listar), null, AuthController.Mapear(usuario, roles));
    }

    /// <summary>Reemplaza los roles del usuario por los indicados.</summary>
    [HttpPut("{id:long}/roles")]
    public async Task<ActionResult<UsuarioResponse>> CambiarRoles(long id, CambiarRolesRequest request)
    {
        var usuario = await userManager.FindByIdAsync(id.ToString());
        if (usuario is null)
            return NotFound(new { mensaje = "No se encontró el usuario." });

        var nuevos = NormalizarRoles(request.Roles, out var error);
        if (error is not null)
            return BadRequest(new { mensaje = error });
        if (EsUsuarioActual(id) && !nuevos.Contains(Roles.Administrador))
            return BadRequest(new { mensaje = "No podés quitarte el rol ADMINISTRADOR a vos mismo." });

        var actuales = await userManager.GetRolesAsync(usuario);
        var resultado = await userManager.RemoveFromRolesAsync(usuario, actuales.Except(nuevos));
        if (resultado.Succeeded)
            resultado = await userManager.AddToRolesAsync(usuario, nuevos.Except(actuales));
        if (!resultado.Succeeded)
            return ErroresIdentity(resultado);

        // Invalida los tokens emitidos antes del cambio: el usuario debe volver a iniciar sesión.
        await userManager.UpdateSecurityStampAsync(usuario);
        await RevisarAdministradoresAsync();
        return Ok(AuthController.Mapear(usuario, nuevos));
    }

    /// <summary>Activa o desactiva un usuario. No se borran usuarios: quedan para la auditoría.</summary>
    [HttpPut("{id:long}/estado")]
    public async Task<ActionResult<UsuarioResponse>> CambiarEstado(long id, CambiarEstadoRequest request)
    {
        var usuario = await userManager.FindByIdAsync(id.ToString());
        if (usuario is null)
            return NotFound(new { mensaje = "No se encontró el usuario." });
        if (EsUsuarioActual(id) && !request.Activo)
            return BadRequest(new { mensaje = "No podés desactivar tu propio usuario." });

        usuario.Activo = request.Activo;
        var resultado = await userManager.UpdateAsync(usuario);
        if (!resultado.Succeeded)
            return ErroresIdentity(resultado);
        // Al desactivar, los tokens vigentes dejan de servir de inmediato.
        if (!request.Activo)
            await userManager.UpdateSecurityStampAsync(usuario);
        await RevisarAdministradoresAsync();
        return Ok(AuthController.Mapear(usuario, await userManager.GetRolesAsync(usuario)));
    }

    /// <summary>
    /// Restablece la contraseña de otro usuario que la olvidó. Cierra sus sesiones y,
    /// si la cuenta estaba bloqueada por intentos fallidos, la desbloquea. Al entrar va a tener que cambiarla.
    /// </summary>
    [HttpPut("{id:long}/password")]
    public async Task<IActionResult> RestablecerPassword(long id, RestablecerPasswordRequest request)
    {
        // La propia se cambia en /api/auth/password, que pide la contraseña actual.
        if (EsUsuarioActual(id))
            return BadRequest(new { mensaje = "Para cambiar tu propia contraseña tenés que indicar la actual." });
        var usuario = await userManager.FindByIdAsync(id.ToString());
        if (usuario is null)
            return NotFound(new { mensaje = "No se encontró el usuario." });

        // El reset de Identity valida los requisitos, renueva el sello de seguridad y guarda la marca en un solo paso.
        usuario.DebeCambiarPassword = true;
        var token = await userManager.GeneratePasswordResetTokenAsync(usuario);
        var resultado = await userManager.ResetPasswordAsync(usuario, token, request.PasswordNueva);
        if (!resultado.Succeeded)
            return BadRequest(new
            {
                mensaje = "La contraseña nueva no cumple los requisitos.",
                errores = resultado.Errors.Select(e => e.Description)
            });

        resultado = await userManager.SetLockoutEndDateAsync(usuario, null);
        if (resultado.Succeeded)
            resultado = await userManager.ResetAccessFailedCountAsync(usuario);
        return resultado.Succeeded ? NoContent() : ErroresIdentity(resultado);
    }

    /// <summary>El cambio ya se guardó: si falla el aviso, queda en el log y se revisa de nuevo al día siguiente.</summary>
    private async Task RevisarAdministradoresAsync()
    {
        try
        {
            await aviso.RevisarAsync(CancellationToken.None);
        }
        catch (Exception e)
        {
            logger.LogError(ISSUNNE.Api.Monitoreo.Errores.ParaRegistrar(e), "No se pudo revisar cuántos administradores generales hay.");
        }
    }

    private bool EsUsuarioActual(long id) => User.FindFirstValue("sub") == id.ToString();

    private static List<string> NormalizarRoles(IEnumerable<string> roles, out string? error)
    {
        var normalizados = roles.Where(r => !string.IsNullOrWhiteSpace(r))
            .Select(r => r.Trim().ToUpperInvariant()).Distinct().ToList();
        error = normalizados.Count == 0
            ? "Indicá al menos un rol."
            : normalizados.FirstOrDefault(r => !Roles.Todos.Contains(r)) is { } invalido
                ? $"Rol inválido: {invalido}. Los roles permitidos son {string.Join(", ", Roles.Todos)}."
                : null;
        return normalizados;
    }

    private BadRequestObjectResult ErroresIdentity(IdentityResult resultado) =>
        BadRequest(new { mensaje = "No se pudo guardar el usuario.", errores = resultado.Errors.Select(e => e.Description) });
}
