using System.Security.Claims;
using System.Text;
using ISSUNNE.Api.Models;
using Microsoft.Extensions.Options;
using Microsoft.IdentityModel.JsonWebTokens;
using Microsoft.IdentityModel.Tokens;

namespace ISSUNNE.Api.Auth;

public class TokenService(IOptions<JwtOptions> options)
{
    public const string ClaimSelloSeguridad = "sst";

    private readonly JwtOptions _opciones = options.Value;

    public (string Token, DateTime Expira) CrearToken(Usuario usuario, IEnumerable<string> roles)
    {
        var expira = DateTime.UtcNow.AddMinutes(_opciones.ExpiracionMinutos);

        var claims = new List<Claim>
        {
            new(JwtRegisteredClaimNames.Sub, usuario.Id.ToString()),
            new(JwtRegisteredClaimNames.Email, usuario.Email ?? string.Empty),
            new(JwtRegisteredClaimNames.Name, usuario.Nombre),
            new(JwtRegisteredClaimNames.Jti, Guid.NewGuid().ToString()),
            // Sello de seguridad: cambia al modificar roles, estado o contraseña, e invalida los tokens anteriores.
            new(ClaimSelloSeguridad, usuario.SecurityStamp ?? string.Empty)
        };
        claims.AddRange(roles.Select(r => new Claim("role", r)));

        var descriptor = new SecurityTokenDescriptor
        {
            Issuer = _opciones.Issuer,
            Audience = _opciones.Audience,
            Subject = new ClaimsIdentity(claims),
            Expires = expira,
            SigningCredentials = new SigningCredentials(
                new SymmetricSecurityKey(Encoding.UTF8.GetBytes(_opciones.Key)), SecurityAlgorithms.HmacSha256)
        };

        return (new JsonWebTokenHandler().CreateToken(descriptor), expira);
    }
}
