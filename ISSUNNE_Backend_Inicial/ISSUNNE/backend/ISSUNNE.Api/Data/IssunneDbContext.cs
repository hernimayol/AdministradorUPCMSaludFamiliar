using ISSUNNE.Api.Models;
using Microsoft.AspNetCore.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.ChangeTracking;
// El contexto ya tiene una propiedad Roles, la de Identity.
using RolesIssunne = ISSUNNE.Api.Auth.Roles;

namespace ISSUNNE.Api.Data;

public class IssunneDbContext(DbContextOptions<IssunneDbContext> options, IHttpContextAccessor http)
    : IdentityDbContext<Usuario, IdentityRole<long>, long>(options)
{
    public DbSet<Paciente> Pacientes => Set<Paciente>();
    public DbSet<Programa> Programas => Set<Programa>();
    public DbSet<Sede> Sedes => Set<Sede>();
    public DbSet<PacientePrograma> PacienteProgramas => Set<PacientePrograma>();
    public DbSet<MetaUpcm> Metas => Set<MetaUpcm>();
    public DbSet<TipoGasto> TiposGasto => Set<TipoGasto>();
    public DbSet<Importacion> Importaciones => Set<Importacion>();
    public DbSet<FilaImportacion> FilasImportacion => Set<FilaImportacion>();
    public DbSet<RegistroAuditoria> Auditoria => Set<RegistroAuditoria>();
    public DbSet<RetencionAuditoria> RetencionAuditoria => Set<RetencionAuditoria>();
    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();
    public DbSet<NotificacionLeida> NotificacionesLeidas => Set<NotificacionLeida>();
    public DbSet<Mensaje> Mensajes => Set<Mensaje>();
    public DbSet<MensajeLeido> MensajesLeidos => Set<MensajeLeido>();

    /// <summary>
    /// Guarda los cambios y su auditoría en la misma transacción: si falla una parte, no queda ninguna.
    /// No pasan por acá ExecuteUpdate, ExecuteDelete ni el SQL directo: no usarlos para modificar datos. La única
    /// excepción es <see cref="DepuradorAuditoria"/>, que borra registros de la misma auditoría y deja asentado cuántos.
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
        foreach (var cambio in cambios)
        {
            var (sedeId, pacienteId) = await PertenenciaAsync(cambio.Entrada, cancellationToken);
            Auditoria.Add(Auditor.Registrar(cambio, UsuarioActualId, sedeId, pacienteId));
        }
        await base.SaveChangesAsync(acceptAllChangesOnSuccess, cancellationToken);

        if (transaccion is not null)
            await transaccion.CommitAsync(cancellationToken);
        return filas;
    }

    /// <summary>
    /// Importar y unir fichas se hacen de a uno por vez en todo el sistema. Hay que abrir la transacción antes y leer los
    /// datos después: el turno se suelta cuando la transacción termina.
    /// </summary>
    public Task EsperarTurnoAsync(CancellationToken cancellationToken) => Database.ExecuteSqlRawAsync("""
        DECLARE @r INT;
        EXEC @r = sp_getapplock @Resource = 'ISSUNNE_IMPORTACION', @LockMode = 'Exclusive', @LockOwner = 'Transaction', @LockTimeout = 60000;
        IF @r < 0 THROW 50000, 'Hay otra importación o unión de fichas en curso.', 1;
        """, cancellationToken);

    /// <summary>
    /// Registra que el usuario vio datos. Hay que llamarlo antes de responder: si falla, los datos no se muestran.
    /// </summary>
    /// <param name="sede">Si los datos son de una sola sede. Si no se indica, la de quien consulta.</param>
    public async Task RegistrarConsultaAsync(
        string accion, string entidad, string entidadId, object? detalle, CancellationToken cancellationToken, string? sede = null)
    {
        var sedeId = sede is null ? await SedeActualIdAsync(cancellationToken) : await SedeIdAsync(sede, cancellationToken);
        Auditoria.Add(Auditor.Consulta(accion, entidad, entidadId, detalle, UsuarioActualId, sedeId));
        await SaveChangesAsync(cancellationToken);
    }

    /// <summary>
    /// De qué sede y de qué paciente es un dato. Lo que cuelga de un programa del paciente se reconoce por su clave
    /// foránea, así que una tabla nueva funciona sin agregarla acá. FindAsync no consulta la base si ya está cargado.
    /// </summary>
    private async Task<(short? SedeId, long? PacienteId)> PertenenciaAsync(EntityEntry entrada, CancellationToken cancellationToken)
    {
        switch (entrada.Entity)
        {
            case Paciente p: return (await SedeActualIdAsync(cancellationToken), p.PacienteId);
            case PacientePrograma v: return (v.SedeId, v.PacienteId);
            case Importacion i: return (i.SedeId, null);
            case MetaUpcm m: return (m.SedeId, null);
            case TipoGasto t: return (t.SedeId, null);
        }
        var vinculoId = Clave("PacienteProgramaId");
        if (vinculoId is null && Clave("RegistroUPCMId") is { } upcm)
            vinculoId = (await FindAsync<RegistroUpcm>([upcm], cancellationToken))?.PacienteProgramaId;
        if (vinculoId is null && Clave("RegistroSFId") is { } saludFamiliar)
            vinculoId = (await FindAsync<RegistroSaludFamiliar>([saludFamiliar], cancellationToken))?.PacienteProgramaId;
        if (vinculoId is null)
            return (null, null);
        var vinculo = await FindAsync<PacientePrograma>([vinculoId.Value], cancellationToken);
        return (vinculo?.SedeId, vinculo?.PacienteId);

        long? Clave(string nombre) =>
            entrada.Metadata.FindProperty(nombre) is null ? null : (long?)entrada.Property(nombre).CurrentValue;
    }

    /// <summary>La sede de quien está usando la API. Null si trabaja en las dos o si no hay una sesión iniciada.</summary>
    private async Task<short?> SedeActualIdAsync(CancellationToken cancellationToken) =>
        http.HttpContext?.User is { } usuario && RolesIssunne.SedesDe(usuario) is { Count: 1 } sedes
            ? await SedeIdAsync(sedes.Single(), cancellationToken)
            : null;

    private async Task<short> SedeIdAsync(string codigo, CancellationToken cancellationToken)
    {
        if (!_sedes.TryGetValue(codigo, out var id))
            _sedes[codigo] = id = await Sedes.Where(s => s.Codigo == codigo).Select(s => s.SedeId).SingleAsync(cancellationToken);
        return id;
    }

    private readonly Dictionary<string, short> _sedes = new(StringComparer.OrdinalIgnoreCase);

    /// <summary>Los tipos de gasto de esas sedes, en orden, con la sede y el programa cargados.</summary>
    public Task<List<TipoGasto>> TiposDeGastoAsync(IReadOnlyCollection<string> sedes, CancellationToken cancellationToken) =>
        TiposGasto.AsNoTracking().Include(t => t.Sede).Include(t => t.Programa).Where(t => sedes.Contains(t.Sede.Codigo))
            .OrderByDescending(t => t.Clase).ThenBy(t => t.Orden).ThenBy(t => t.Nombre).ToListAsync(cancellationToken);

    /// <summary>Los tipos de gasto de la sede y el programa del vínculo.</summary>
    public static List<TipoGasto> TiposDel(IEnumerable<TipoGasto> tipos, PacientePrograma vinculo) =>
        tipos.Where(t => t.Sede.Codigo == vinculo.Sede.Codigo && t.Programa.Codigo == vinculo.Programa.Codigo).ToList();

    /// <summary>El valor de cada meta, por código, en cada una de esas sedes.</summary>
    public async Task<Dictionary<string, Dictionary<string, decimal>>> ValoresDeMetasAsync(
        IReadOnlyCollection<string> sedes, CancellationToken cancellationToken) =>
        (await Metas.AsNoTracking().Where(m => sedes.Contains(m.Sede.Codigo))
            .Select(m => new { Sede = m.Sede.Codigo, m.Codigo, m.Valor }).ToListAsync(cancellationToken))
        .GroupBy(m => m.Sede).ToDictionary(g => g.Key, g => g.ToDictionary(m => m.Codigo, m => m.Valor));

    private long? UsuarioActualId =>
        long.TryParse(http.HttpContext?.User.FindFirst("sub")?.Value, out var id) ? id : null;

    /// <summary>No se usa, para que ningún cambio quede sin auditar.</summary>
    public override int SaveChanges(bool acceptAllChangesOnSuccess) =>
        throw new NotSupportedException("Usá SaveChangesAsync, que registra la auditoría.");

    protected override void OnModelCreating(ModelBuilder modelBuilder)
    {
        base.OnModelCreating(modelBuilder);
        ConfigurarIdentity(modelBuilder);
        ConfigurarUpcm(modelBuilder);
        ConfigurarSaludFamiliar(modelBuilder);
        ConfigurarImportaciones(modelBuilder);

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
            entity.HasOne(x => x.RegistroUpcm).WithOne().HasForeignKey<RegistroUpcm>(x => x.PacienteProgramaId);
            entity.HasOne(x => x.RegistroSaludFamiliar).WithOne().HasForeignKey<RegistroSaludFamiliar>(x => x.PacienteProgramaId);
            entity.HasMany(x => x.Derivaciones).WithOne().HasForeignKey(x => x.PacienteProgramaId);
        });

        modelBuilder.Entity<Derivacion>(entity =>
        {
            entity.ToTable("Derivaciones");
            entity.HasKey(x => x.DerivacionId);
            entity.Property(x => x.Profesion).HasMaxLength(100).IsRequired();
            entity.Property(x => x.FechaTurno).HasColumnType("date");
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

        modelBuilder.Entity<RetencionAuditoria>(entity =>
        {
            entity.ToTable("RetencionAuditoria");
            entity.HasKey(x => x.Accion);
            entity.Property(x => x.Accion).HasMaxLength(20).IsUnicode(false);
        });

        modelBuilder.Entity<Notificacion>(entity =>
        {
            entity.ToTable("Notificaciones");
            entity.HasKey(x => x.NotificacionId);
            entity.Property(x => x.Fecha).HasColumnType("datetime2(0)");
            entity.Property(x => x.Tipo).HasMaxLength(40).IsUnicode(false).IsRequired();
            entity.Property(x => x.Titulo).HasMaxLength(200).IsRequired();
            entity.Property(x => x.Mensaje).HasMaxLength(2000).IsRequired();
            entity.Property(x => x.Enlace).HasMaxLength(200);
            entity.Property(x => x.Clave).HasMaxLength(150);
            entity.HasOne<Sede>().WithMany().HasForeignKey(x => x.SedeId);
        });

        modelBuilder.Entity<NotificacionLeida>(entity =>
        {
            entity.ToTable("NotificacionesLeidas");
            entity.HasKey(x => new { x.NotificacionId, x.UsuarioId });
            entity.Property(x => x.Fecha).HasColumnType("datetime2(0)");
            entity.HasOne<Notificacion>().WithMany().HasForeignKey(x => x.NotificacionId).OnDelete(DeleteBehavior.Cascade);
            entity.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId);
        });

        modelBuilder.Entity<Mensaje>(entity =>
        {
            entity.ToTable("Mensajes");
            entity.HasKey(x => x.MensajeId);
            entity.Property(x => x.Fecha).HasColumnType("datetime2(0)");
            entity.Property(x => x.Texto).HasMaxLength(2000).IsRequired();
            entity.HasOne<Sede>().WithMany().HasForeignKey(x => x.SedeId);
            entity.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId);
        });

        modelBuilder.Entity<MensajeLeido>(entity =>
        {
            entity.ToTable("MensajesLeidos");
            entity.HasKey(x => new { x.UsuarioId, x.SedeId });
            entity.HasOne<Sede>().WithMany().HasForeignKey(x => x.SedeId);
            entity.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId);
        });
    }

    private static void ConfigurarUpcm(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistroUpcm>(entity =>
        {
            entity.ToTable("RegistroUPCM");
            entity.HasKey(x => x.RegistroUPCMId);
            entity.Property(x => x.IdPacienteOrigen).HasMaxLength(100);
            entity.Property(x => x.FechaIngreso).HasColumnType("date");
            entity.Property(x => x.ObraSocialSector).HasMaxLength(160);
            entity.Property(x => x.MotivoIngreso).HasMaxLength(500);
            entity.Property(x => x.RiesgoCVInicial).HasMaxLength(80);
            entity.Property(x => x.PesoInicialKg).HasPrecision(7, 2);
            entity.Property(x => x.TallaInicialM).HasPrecision(4, 2);
            entity.Property(x => x.CinturaInicialCm).HasPrecision(7, 2);
            entity.Property(x => x.HbA1cInicial).HasPrecision(5, 2);
            entity.Property(x => x.LDLInicial).HasPrecision(7, 2);
            entity.Property(x => x.TrigliceridosIniciales).HasPrecision(7, 2);
            entity.Property(x => x.MetaHbA1c).HasPrecision(5, 2);
            entity.Property(x => x.MotivoMetaHbA1c).HasMaxLength(300);
            entity.HasMany(x => x.Factores).WithOne().HasForeignKey(x => x.RegistroUPCMId);
            entity.HasMany(x => x.Atenciones).WithOne().HasForeignKey(x => x.RegistroUPCMId);
            entity.HasMany(x => x.Seguimientos).WithOne().HasForeignKey(x => x.RegistroUPCMId);
            entity.HasMany(x => x.Gastos).WithOne().HasForeignKey(x => x.RegistroUPCMId);
        });
        modelBuilder.Entity<FactorRiesgoUpcm>(entity =>
        {
            entity.ToTable("FactoresRiesgoUPCM");
            entity.HasKey(x => x.FactorRiesgoId);
            entity.Property(x => x.CodigoFactor).HasMaxLength(30).IsUnicode(false).IsRequired();
            entity.Property(x => x.Detalle).HasMaxLength(500);
        });
        modelBuilder.Entity<AtencionUpcm>(entity =>
        {
            entity.ToTable("AtencionesUPCM");
            entity.HasKey(x => x.AtencionUPCMId);
            entity.Property(x => x.FechaAtencion).HasColumnType("date");
            entity.Property(x => x.CircuitoCompleto).HasMaxLength(80);
            entity.Property(x => x.DerivacionesOtorgadas).HasMaxLength(500);
            entity.Property(x => x.RealizoCircuitoMismoDia).HasMaxLength(100);
            entity.Property(x => x.AsistioNutricion).HasMaxLength(80);
            entity.Property(x => x.AsistioPsicologia).HasMaxLength(80);
            entity.Property(x => x.DebeVolver).HasMaxLength(40);
            entity.Property(x => x.DebeColocarseMapa24hs).HasMaxLength(40);
            entity.Property(x => x.EstudiosRealizados).HasMaxLength(100);
            entity.Property(x => x.VolvioDespuesEstudios).HasMaxLength(40);
            entity.Property(x => x.MotivoAusenciaCancelacion).HasMaxLength(1000);
            entity.Property(x => x.CalculoRiesgoRealizado).HasMaxLength(40);
            entity.Property(x => x.FuenteHoja).HasMaxLength(80);
        });
        modelBuilder.Entity<SeguimientoUpcm>(entity =>
        {
            entity.ToTable("SeguimientosUPCM");
            entity.HasKey(x => x.SeguimientoUPCMId);
            entity.Property(x => x.FechaControl).HasColumnType("date");
            entity.Property(x => x.ProximoControl).HasColumnType("date");
            entity.Property(x => x.PesoKg).HasPrecision(7, 2);
            entity.Property(x => x.CinturaCm).HasPrecision(7, 2);
            entity.Property(x => x.HbA1c).HasPrecision(5, 2);
            entity.Property(x => x.LDL).HasPrecision(7, 2);
            entity.Property(x => x.Trigliceridos).HasPrecision(7, 2);
            entity.Property(x => x.AdherenciaPorcentaje).HasPrecision(5, 2);
            entity.Property(x => x.TabaquismoActual).HasMaxLength(40);
            entity.Property(x => x.Hipoglucemias).HasMaxLength(500);
            entity.Property(x => x.EventosCVInternaciones).HasMaxLength(1000);
            entity.Property(x => x.EducacionRecibida).HasMaxLength(500);
            entity.Property(x => x.EstadoGlobal).HasMaxLength(100);
            entity.Property(x => x.FuenteHoja).HasMaxLength(80);
        });
        modelBuilder.Entity<GastoUpcm>(entity =>
        {
            entity.ToTable("GastosUPCM");
            entity.HasKey(x => x.GastoId);
            entity.Property(x => x.Fecha).HasColumnType("date");
            entity.Property(x => x.Categoria).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Importe).HasPrecision(18, 2);
            entity.Property(x => x.Observaciones).HasMaxLength(500);
        });
        modelBuilder.Entity<TipoGasto>(entity =>
        {
            entity.ToTable("TiposGasto");
            entity.HasKey(x => x.TipoGastoId);
            entity.HasOne(x => x.Sede).WithMany().HasForeignKey(x => x.SedeId);
            entity.HasOne(x => x.Programa).WithMany().HasForeignKey(x => x.ProgramaId);
            entity.Property(x => x.Codigo).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Nombre).HasMaxLength(100).IsRequired();
            entity.Property(x => x.Clase).HasMaxLength(10).IsUnicode(false).IsRequired();
        });
        modelBuilder.Entity<MetaUpcm>(entity =>
        {
            entity.ToTable("MetasUPCM");
            entity.HasKey(x => new { x.SedeId, x.Codigo });
            entity.HasOne(x => x.Sede).WithMany().HasForeignKey(x => x.SedeId);
            entity.Property(x => x.Codigo).HasMaxLength(20).IsUnicode(false);
            entity.Property(x => x.Valor).HasPrecision(7, 2);
        });
    }

    private static void ConfigurarSaludFamiliar(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<RegistroSaludFamiliar>(entity =>
        {
            entity.ToTable("RegistroSaludFamiliar");
            entity.HasKey(x => x.RegistroSFId);
            entity.Property(x => x.NumeroPacienteOrigen).HasMaxLength(100);
            entity.Property(x => x.FechaRegistro).HasColumnType("date");
            entity.Property(x => x.FechaAsignacionEquipo).HasColumnType("date");
            entity.Property(x => x.FechaConsultaInicial).HasColumnType("date");
            entity.Property(x => x.FechaPlanCuidados).HasColumnType("date");
            entity.Property(x => x.TipoCircuito).HasMaxLength(100);
            entity.Property(x => x.MedicoReferente).HasMaxLength(160);
            entity.Property(x => x.LocalidadSector).HasMaxLength(160);
            entity.Property(x => x.MotivoIncorporacion).HasMaxLength(500);
            entity.Property(x => x.GrupoRiesgoInicial).HasMaxLength(30);
            entity.Property(x => x.GrupoFamiliar).HasMaxLength(300);
            entity.HasMany(x => x.Gastos).WithOne().HasForeignKey(x => x.RegistroSFId);
            entity.HasMany(x => x.Atenciones).WithOne().HasForeignKey(x => x.RegistroSFId);
            entity.HasMany(x => x.Familiares).WithOne().HasForeignKey(x => x.RegistroSFId);
        });
        modelBuilder.Entity<AtencionSaludFamiliar>(entity =>
        {
            entity.ToTable("AtencionesSF");
            entity.HasKey(x => x.AtencionSFId);
            entity.Property(x => x.FechaAtencion).HasColumnType("date");
            entity.Property(x => x.MotivoConsulta).HasMaxLength(500);
            entity.Property(x => x.MedicoAtendio).HasMaxLength(160);
            entity.Property(x => x.PesoKg).HasPrecision(7, 2);
            entity.Property(x => x.Derivaciones).HasMaxLength(500);
            entity.Property(x => x.DebeVolver).HasMaxLength(40);
            entity.Property(x => x.ProximoTurno).HasColumnType("date");
            entity.Property(x => x.MotivoAusenciaCancelacion).HasMaxLength(1000);
        });
        modelBuilder.Entity<FamiliarSaludFamiliar>(entity =>
        {
            entity.ToTable("FamiliaresSF");
            entity.HasKey(x => x.FamiliarId);
            entity.Property(x => x.NombreCompleto).HasMaxLength(200).IsRequired();
            entity.Property(x => x.DNI).HasMaxLength(8).IsUnicode(false).IsRequired();
        });
        modelBuilder.Entity<GastoSaludFamiliar>(entity =>
        {
            entity.ToTable("GastosSaludFamiliar");
            entity.HasKey(x => x.GastoId);
            entity.Property(x => x.Fecha).HasColumnType("date");
            entity.Property(x => x.Categoria).HasMaxLength(120).IsRequired();
            entity.Property(x => x.Importe).HasPrecision(18, 2);
            entity.Property(x => x.Observaciones).HasMaxLength(500);
        });
    }

    private static void ConfigurarImportaciones(ModelBuilder modelBuilder)
    {
        modelBuilder.Entity<Importacion>(entity =>
        {
            entity.ToTable("Importaciones");
            entity.HasKey(x => x.ImportacionId);
            entity.Property(x => x.NombreArchivo).HasMaxLength(260).IsRequired();
            entity.Property(x => x.FechaImportacion).HasColumnType("datetime2(0)");
            // Si dos personas confirman o cancelan a la vez, la segunda falla en lugar de cargar todo de nuevo.
            entity.Property(x => x.Estado).HasMaxLength(20).IsUnicode(false).IsRequired().IsConcurrencyToken();
            entity.HasOne(x => x.Sede).WithMany().HasForeignKey(x => x.SedeId);
            entity.HasOne<Usuario>().WithMany().HasForeignKey(x => x.UsuarioId);
            entity.HasMany(x => x.Filas).WithOne().HasForeignKey(x => x.ImportacionId);
        });
        modelBuilder.Entity<FilaImportacion>(entity =>
        {
            entity.ToTable("FilasImportacion");
            entity.HasKey(x => x.FilaImportacionId);
            entity.Property(x => x.Hoja).HasMaxLength(120).IsRequired();
            entity.Property(x => x.TipoHoja).HasMaxLength(20).IsUnicode(false).IsRequired();
            entity.Property(x => x.DNIOrigen).HasMaxLength(40);
            entity.Property(x => x.IdentificadorOrigen).HasMaxLength(100);
            entity.Property(x => x.EstadoValidacion).HasMaxLength(20).IsUnicode(false).IsRequired();
            entity.HasOne(x => x.Paciente).WithMany().HasForeignKey(x => x.PacienteId);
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
