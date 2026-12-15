using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Data;

public class IssunneDbContext(DbContextOptions<IssunneDbContext> options, IHttpContextAccessor http)
    : IdentityDbContext<Usuario, IdentityRole<long>, long>(options)
{
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Programa> Programas => Set<Programa>();
    public DbSet<Sede> Sedes => Set<Sede>();
    public DbSet<PacientePrograma> PacienteProgramas => Set<PacientePrograma>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();

    /// <summary>
    /// Guarda los cambios y su auditoría en la misma transacción: si falla una parte, no queda ninguna.
    /// No pasan por acá ExecuteUpdate, ExecuteDelete ni el SQL directo: no usarlos para modificar datos.
    /// </summary>
    public override async Task<int> SaveChangesAsync(bool acceptAllChangesOnSuccess, CancellationToken cancellationToken = default)
    {
        var cambios = Auditor.Detectar(ChangeTracker);
        if (cambios.Count == 0)
            return await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        // Si quien llama ya abrió una transacción, se usa esa y la confirma quien llama.
        await using var transaccion = Database.CurrentTransaction is null
            ? await Database.BeginTransactionAsync(cancellationToken)
            : null;

        var filas = await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);
        Auditoria.AddRange(cambios.Select(c => Auditor.Registrar(c, UsuarioActualId)));
        await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        if (transaccion is not null)
            await transaccion.CommitAsync(cancellationToken);
        return filas;
    }

    /// <summary>
    /// Registra que el usuario vio datos. Hay que llamarlo antes de responder: si falla, los datos no se muestran.
    /// </summary>
    public Task RegistrarConsultaAsync(
        string accion, string entidad, string entidadId, object? detalle, CancellationToken cancellationToken)
    {
        Auditoria.Add(Auditor.Consulta(accion, entidad, entidadId, detalle, UsuarioActualId));
        return SaveChangesAsync(cancellationToken);
    }

    private long? UsuarioActualId =>
        long.TryParse(http.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : null;

    /// <summary>No se usa, para que ningún cambio quede sin auditar.</summary>
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Usá SaveChangesAsync, que registra la auditoría.");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigurarIdentity(modelBuilder);

        modelBuilder.Entity<Paciente>(entity =>
        {
            entity.ToTable("Pacientes");
            entity.HasKey(x => x.PacienteId);
            entity.Property(x => x.DNI).HasMaxLength(20).IsUnicode(false);
            entity.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Apellido).HasMaxLength(120);
            entity.Property(x => x.Sexo).HasMaxLength(30);
            entity.Property(x => x.Telefono).HasMaxLength(40);
            entity.Property(x => x.Email).HasMaxLength(254);
            entity.Property(x => x.ObservacionesIdentidad).HasMaxLength(1000);
            entity.Property(x => x.FechaAlta).HasColumnType("datetime2(0)");
            entity.HasIndex(x => x.DNI).IsUnique().HasFilter("[DNI] IS NOT NULL AND [DNIValidado]=(1)");
        });

        modelBuilder.Entity<Programa>(entity =>
        {
            entity.ToTable("Programas");
            entity.HasKey(x => x.ProgramaId);
            entity.Property(x => x.Codigo).HasMaxLength(20).IsUnicode(false).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.Codigo).IsUnique();
        });

        modelBuilder.Entity<PacientePrograma>(entity =>
        {
            entity.ToTable("PacientePrograma");
            entity.HasKey(x => x.PacienteProgramaId);
            entity.Property(x => x.Estado).HasMaxLength(20).IsUnicode(false).IsRequired();
            entity.Property(x => x.CodigoOrigen).HasMaxLength(100);
            entity.Property(x => x.Observaciones).HasMaxLength(1000);
            entity.HasIndex(x => new { x.PacienteId, x.ProgramaId, x.SedeId }).IsUnique();
            entity.HasOne(x => x.Paciente).WithMany(x => x.Programas).HasForeignKey(x => x.PacienteId);
            entity.HasOne(x => x.Programa).WithMany(x => x.Pacientes).HasForeignKey(x => x.ProgramaId);
            entity.HasOne(x => x.Sede).WithMany().HasForeignKey(x => x.SedeId);
        });

        modelBuilder.Entity<Sede>(entity =>
        {
            entity.ToTable("Sedes");
            entity.HasKey(x => x.SedeId);
            entity.Property(x => x.Codigo).HasMaxLength(20).IsUnicode(false).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(120).IsRequired();
            entity.HasIndex(x => x.Codigo).IsUnique();
        });

        modelBuilder.Entity<RegistroAuditoria>(entity =>
        {
            entity.ToTable("Auditoria");
            entity.HasKey(x => x.AuditoriaId);
            entity.Property(x => x.Entidad).HasMaxLength(100).IsRequired();
            entity.Property(x => x.EntidadId).HasMaxLength(80).IsRequired();
            entity.Property(x => x.Accion).HasMaxLength(20).IsUnicode(false).IsRequired();
            entity.Property(x => x.Fecha).HasColumnType("datetime2(0)");
            entity.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId);
        });
    }

    /// <summary>
    /// Identity usa la tabla dbo.Usuarios del esquema inicial (así Auditoria e Importaciones
    /// siguen apuntando a ella) y nombres de tabla en español para el resto.
    /// Las tablas se crean con database/scripts/002_ISSUNNE_Identity.sql (y 003 para DebeCambiarPassword).
    /// </summary>
    private static void ConfigurarIdentity(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Usuario>(entity =>
        {
            entity.ToTable("Usuarios");
            entity.Property(x => x.Id).HasColumnName("UsuarioId");
            entity.Property(x => x.Nombre).HasMaxLength(160).IsRequired();
            entity.Property(x => x.Email).HasMaxLength(254).IsRequired();
            entity.Property(x => x.FechaAlta).HasColumnType("datetime2(0)");
        });
        modelBuilder.Entity<IdentityRole<long>>(entity =>
        {
            entity.ToTable("Roles");
            entity.Property(x => x.Id).HasColumnName("RolId");
        });
        modelBuilder.Entity<IdentityUserRole<long>>(entity =>
        {
            entity.ToTable("UsuarioRoles");
            entity.Property(x => x.UserId).HasColumnName("UsuarioId");
            entity.Property(x => x.RoleId).HasColumnName("RolId");
        });
        modelBuilder.Entity<IdentityUserClaim<long>>(entity =>
        {
            entity.ToTable("UsuarioClaims");
            entity.Property(x => x.UserId).HasColumnName("UsuarioId");
        });
        modelBuilder.Entity<IdentityUserLogin<long>>(entity =>
        {
            entity.ToTable("UsuarioLogins");
            entity.Property(x => x.UserId).HasColumnName("UsuarioId");
        });
        modelBuilder.Entity<IdentityUserToken<long>>(entity =>
        {
            entity.ToTable("UsuarioTokens");
            entity.Property(x => x.UserId).HasColumnName("UsuarioId");
        });
        modelBuilder.Entity<IdentityRoleClaim<long>>(entity =>
        {
            entity.ToTable("RolClaims");
            entity.Property(x => x.RoleId).HasColumnName("RolId");
        });
    }
}
