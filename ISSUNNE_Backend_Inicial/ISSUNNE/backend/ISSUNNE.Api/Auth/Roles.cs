using System.Security.Claims;

namespace ISSUNNE.Api.Auth;

/// <summary>
/// Roles del sistema. Los roles de programa usan el mismo código que dbo.Programas,
/// así el rol indica directamente a qué programa tiene acceso el usuario.
/// </summary>
public static class Roles
{
    public const string Administrador = "ADMINISTRADOR";
    public const string SaludFamiliar = "SALUD_FAMILIAR";
    public const string Upcm = "UPCM";

    public static readonly IReadOnlyList<string> Todos = [Administrador, SaludFamiliar, Upcm];
    public static readonly IReadOnlyList<string> DePrograma = [SaludFamiliar, Upcm];

    /// <summary>Para [Authorize(Roles = ...)]: cualquier rol que da acceso a datos de pacientes.</summary>
    public const string CualquierPrograma = SaludFamiliar + "," + Upcm;

    /// <summary>Códigos de programa a los que el usuario tiene acceso según sus roles.</summary>
    public static IReadOnlySet<string> ProgramasDe(ClaimsPrincipal usuario) =>
        DePrograma.Where(usuario.IsInRole).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
