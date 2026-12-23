using ISSUNNE.Api.Auth;
using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Data;

/// <summary>
/// Si hay un solo administrador general activo, avisa con una notificación: si se olvida la contraseña, nadie más la
/// puede restablecer. Mientras siga así, avisa de nuevo cada <see cref="DiasEntreAvisos"/> días. Cuando hay dos o más,
/// borra el aviso, que ya no es cierto.
/// </summary>
public class AvisoAdministradores(IssunneDbContext db, UserManager<Usuario> usuarios)
{
    public const int DiasEntreAvisos = 30;

    public async Task RevisarAsync(CancellationToken cancellationToken)
    {
        var activos = (await usuarios.GetUsersInRoleAsync(Roles.Administrador)).Count(u => u.Activo);
        var avisos = db.Notificaciones.Where(n => n.Tipo == TiposNotificacion.UnSoloAdministrador);
        if (activos != 1)
        {
            // Las lecturas se borran con la notificación.
            await avisos.ExecuteDeleteAsync(cancellationToken);
            return;
        }
        var ahora = DateTime.UtcNow;
        if (await avisos.AnyAsync(n => n.Fecha > ahora.AddDays(-DiasEntreAvisos), cancellationToken))
            return;
        // Al repetirlo queda uno solo, otra vez sin leer.
        await using var transaccion = await db.Database.BeginTransactionAsync(cancellationToken);
        await avisos.ExecuteDeleteAsync(cancellationToken);
        db.Notificaciones.Add(new Notificacion
        {
            Fecha = ahora, Tipo = TiposNotificacion.UnSoloAdministrador, Enlace = "/usuarios",
            Titulo = "Hay un solo administrador general",
            Mensaje = "Si se olvida la contraseña o se bloquea su cuenta, nadie más la puede restablecer. "
                + "Conviene crear otro administrador general en Usuarios, para que cada uno pueda restablecer la del otro."
        });
        await db.SaveChangesAsync(cancellationToken);
        await transaccion.CommitAsync(cancellationToken);
    }
}
