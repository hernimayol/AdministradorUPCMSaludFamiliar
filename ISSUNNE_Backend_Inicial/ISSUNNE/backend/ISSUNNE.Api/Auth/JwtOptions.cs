namespace ISSUNNE.Api.Auth;

/// <summary>Sección "Jwt" de la configuración. La clave NO va en appsettings.json: usar user-secrets o variable de entorno Jwt__Key.</summary>
public class JwtOptions
{
    public const string Seccion = "Jwt";

    public string Issuer { get; set; } = "ISSUNNE.Api";
    public string Audience { get; set; } = "ISSUNNE.Front";
    public string Key { get; set; } = string.Empty;
    public int ExpiracionMinutos { get; set; } = 60;
}
