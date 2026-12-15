using System.Security.Claims;

namespace ISSUNNE.Api.Auth;

/// <summary>
/// Roles del sistema. Los roles de sede usan el mismo código que dbo.Sedes,
/// así el rol indica directamente de qué sede puede ver pacientes el usuario.
/// </summary>
public static class Roles
{
    /// <summary>Administrador general: gestiona usuarios y ve las dos sedes.</summary>
    public const string Administrador = "ADMINISTRADOR";
    /// <summary>Administrador de la sede Corrientes. Con los dos roles de sede, un usuario ve ambas.</summary>
    public const string Corrientes = "CORRIENTES";
    public const string Chaco = "CHACO";

    public static readonly IReadOnlyList<string> Todos = [Administrador, Corrientes, Chaco];
    public static readonly IReadOnlyList<string> DeSede = [Corrientes, Chaco];

    /// <summary>Para [Authorize(Roles = ...)]: cualquier rol que da acceso a datos de pacientes.</summary>
    public const string CualquierSede = Administrador + "," + Corrientes + "," + Chaco;

    /// <summary>Códigos de las sedes a las que el usuario tiene acceso según sus roles.</summary>
    public static IReadOnlySet<string> SedesDe(ClaimsPrincipal usuario) =>
        (usuario.IsInRole(Administrador) ? DeSede : DeSede.Where(usuario.IsInRole))
            .ToHashSet(StringComparer.OrdinalIgnoreCase);

    // Roles por programa: sin uso desde que los usuarios son solo administradores de sede, que ven los dos
    // programas. Quedan comentados por si más adelante hay usuarios de un solo programa.
    //
    // public const string SaludFamiliar = "SALUD_FAMILIAR";
    // public const string Upcm = "UPCM";
    //
    // public static readonly IReadOnlyList<string> Todos = [Administrador, SaludFamiliar, Upcm];
    // public static readonly IReadOnlyList<string> DePrograma = [SaludFamiliar, Upcm];
    //
    // /// <summary>Para [Authorize(Roles = ...)]: cualquier rol que da acceso a datos de pacientes.</summary>
    // public const string CualquierPrograma = SaludFamiliar + "," + Upcm;
    //
    // /// <summary>Códigos de programa a los que el usuario tiene acceso según sus roles.</summary>
    // public static IReadOnlySet<string> ProgramasDe(ClaimsPrincipal usuario) =>
    //     DePrograma.Where(usuario.IsInRole).ToHashSet(StringComparer.OrdinalIgnoreCase);
}
