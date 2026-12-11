using ControlMediciones.Domain;
using ControlMediciones.Persistence.Identity;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlMediciones.Persistence.Configurations;

public sealed class ApplicationUserConfiguration : IEntityTypeConfiguration<ApplicationUser>
{
    public void Configure(EntityTypeBuilder<ApplicationUser> builder)
    {
        builder.Property(user => user.DisplayName).HasMaxLength(120).IsRequired();
    }
}

public sealed class PortalConfiguration : IEntityTypeConfiguration<Portal>
{
    public void Configure(EntityTypeBuilder<Portal> builder)
    {
        builder.ToTable("Portales");
        builder.HasKey(portal => portal.Id);
        builder.Property(portal => portal.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(portal => portal.Observaciones).HasMaxLength(1000);
        builder.Property(portal => portal.CreatedAtUtc).IsRequired();
        builder.HasIndex(portal => new { portal.ObraId, portal.Nombre }).IsUnique();
        builder.HasMany(portal => portal.Manos)
            .WithOne(mano => mano.Portal)
            .HasForeignKey(mano => mano.PortalId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ManoConfiguration : IEntityTypeConfiguration<Mano>
{
    public void Configure(EntityTypeBuilder<Mano> builder)
    {
        builder.ToTable("Manos");
        builder.HasKey(mano => mano.Id);
        builder.Property(mano => mano.Nombre).HasMaxLength(80).IsRequired();
        builder.Property(mano => mano.CreatedAtUtc).IsRequired();
        builder.HasIndex(mano => new { mano.PortalId, mano.Nombre }).IsUnique();
        builder.HasMany(mano => mano.Viviendas)
            .WithOne(vivienda => vivienda.Mano)
            .HasForeignKey(vivienda => vivienda.ManoId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ViviendaConfiguration : IEntityTypeConfiguration<Vivienda>
{
    public void Configure(EntityTypeBuilder<Vivienda> builder)
    {
        builder.ToTable("Viviendas");
        builder.HasKey(vivienda => vivienda.Id);
        builder.Property(vivienda => vivienda.Puerta).HasMaxLength(20).IsRequired();
        builder.Property(vivienda => vivienda.Estado).HasConversion<string>().HasMaxLength(16)
            .HasDefaultValue(EstadoVivienda.Activa).IsRequired();
        builder.Property(vivienda => vivienda.Observaciones).HasMaxLength(2000);
        builder.Property(vivienda => vivienda.CreatedAtUtc).IsRequired();
        builder.HasIndex(vivienda => new { vivienda.ManoId, vivienda.Planta, vivienda.Puerta }).IsUnique();
        builder.HasMany(vivienda => vivienda.Habitaciones)
            .WithOne(habitacion => habitacion.Vivienda)
            .HasForeignKey(habitacion => habitacion.ViviendaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}

public sealed class HabitacionConfiguration : IEntityTypeConfiguration<Habitacion>
{
    public void Configure(EntityTypeBuilder<Habitacion> builder)
    {
        builder.ToTable("Habitaciones");
        builder.HasKey(habitacion => habitacion.Id);
        builder.Property(habitacion => habitacion.Nombre).HasMaxLength(80).IsRequired();
        builder.HasIndex(habitacion => habitacion.TipoHabitacionId);
        builder.Property(habitacion => habitacion.CreatedAtUtc).IsRequired();
        builder.HasIndex(habitacion => new { habitacion.ViviendaId, habitacion.Nombre }).IsUnique();
        builder.HasOne(habitacion => habitacion.TipoHabitacion)
            .WithMany(tipo => tipo.Habitaciones)
            .HasForeignKey(habitacion => habitacion.TipoHabitacionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}