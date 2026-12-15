using Microsoft.AspNetCore.Authorization;

namespace ISSUNNE.Api.Auth;

/// <summary>
/// Marca los endpoints que se pueden usar aunque falte cambiar la contraseña inicial o restablecida.
/// </summary>
[AttributeUsage(AttributeTargets.Method)]
public sealed class PermitirPasswordPendienteAttribute : Attribute;

public static class PasswordPendiente
{
    /// <summary>Se agrega al usuario en cada pedido, según la base de datos. No viaja en el token.</summary>
    public const string Claim = "password_pendiente";

    /// <summary>Permite al frontend distinguir este 403 del de falta de permisos.</summary>
    public const string Codigo = "DEBE_CAMBIAR_PASSWORD";

    /// <summary>
    /// Responde 403 a quien todavía no cambió su contraseña, en todos los endpoints con [Authorize] salvo los marcados con
    /// <see cref="PermitirPasswordPendienteAttribute"/>. Los endpoints nuevos quedan protegidos sin hacer nada.
    /// </summary>
    public static IApplicationBuilder UsePasswordPendiente(this IApplicationBuilder app) =>
        app.Use(async (context, next) =>
        {
            var datos = context.GetEndpoint()?.Metadata;
            var publico = datos?.GetMetadata<IAuthorizeData>() is null || datos.GetMetadata<IAllowAnonymous>() is not null;
            if (publico
                || !context.User.HasClaim(c => c.Type == Claim)
                || datos!.GetMetadata<PermitirPasswordPendienteAttribute>() is not null)
            {
                await next(context);
                return;
            }

            context.Response.StatusCode = StatusCodes.Status403Forbidden;
            await context.Response.WriteAsJsonAsync(new
            {
                mensaje = "Antes de seguir tenés que cambiar tu contraseña.",
                codigo = Codigo
            });
        });
}
