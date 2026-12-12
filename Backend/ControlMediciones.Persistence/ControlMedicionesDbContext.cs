using ControlMediciones.Domain;
using ControlMediciones.Persistence.Identity;
using Microsoft.AspNetCore.Identity.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore;

namespace ControlMediciones.Persistence;

public sealed class ControlMedicionesDbContext(DbContextOptions<ControlMedicionesDbContext> options)
    : IdentityDbContext<ApplicationUser>(options)
{
    public DbSet<Obra> Obras => Set<Obra>();

    public DbSet<Portal> Portales => Set<Portal>();

    public DbSet<Escalera> Escaleras => Set<Escalera>();

    public DbSet<Planta> Plantas => Set<Planta>();

    public DbSet<Mano> Manos => Set<Mano>();

    public DbSet<ComposicionHabitacionMano> ComposicionesHabitacionesMano => Set<ComposicionHabitacionMano>();

    public DbSet<Vivienda> Viviendas => Set<Vivienda>();

    public DbSet<Habitacion> Habitaciones => Set<Habitacion>();

    public DbSet<TipoHabitacion> TiposHabitacion => Set<TipoHabitacion>();

    public DbSet<PuntoMedicion> PuntosMedicion => Set<PuntoMedicion>();

    public DbSet<VersionNormativa> VersionesNormativa => Set<VersionNormativa>();

    public DbSet<ReglaNormativa> ReglasNormativa => Set<ReglaNormativa>();

    public DbSet<Inspeccion> Inspecciones => Set<Inspeccion>();

    public DbSet<Medicion> Mediciones => Set<Medicion>();

    public DbSet<AuditEntry> Auditoria => Set<AuditEntry>();

    public DbSet<Notificacion> Notificaciones => Set<Notificacion>();

    public DbSet<OperacionSincronizacion> OperacionesSincronizacion => Set<OperacionSincronizacion>();

    public DbSet<TareaPuestaMarcha> TareasPuestaMarcha => Set<TareaPuestaMarcha>();

    public DbSet<NotaObra> NotasObra => Set<NotaObra>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ControlMedicionesDbContext).Assembly);
    }
}