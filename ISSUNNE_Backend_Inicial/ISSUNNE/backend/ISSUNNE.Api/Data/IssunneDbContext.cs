using ISSUNNE.Api.Models;
using Microsoft.EntityFrameworkCore;

namespace ISSUNNE.Api.Data;

public class IssunneDbContext(DbContextOptions<IssunneDbContext> options) : DbContext(options)
{
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Programa> Programas => Set<Programa>();
    public DbSet<PacientePrograma> PacienteProgramas => Set<PacientePrograma>();

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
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
            entity.HasIndex(x => new { x.PacienteId, x.ProgramaId }).IsUnique();
            entity.HasOne(x => x.Paciente).WithMany(x => x.Programas).HasForeignKey(x => x.PacienteId);
            entity.HasOne(x => x.Programa).WithMany(x => x.Pacientes).HasForeignKey(x => x.ProgramaId);
        });
    }
}
