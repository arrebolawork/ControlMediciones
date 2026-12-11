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

    public DbSet<Mano> Manos => Set<Mano>();

    public DbSet<Vivienda> Viviendas => Set<Vivienda>();

    public DbSet<Habitacion> Habitaciones => Set<Habitacion>();

    protected override void OnModelCreating(ModelBuilder builder)
    {
        base.OnModelCreating(builder);
        builder.ApplyConfigurationsFromAssembly(typeof(ControlMedicionesDbContext).Assembly);
    }
}