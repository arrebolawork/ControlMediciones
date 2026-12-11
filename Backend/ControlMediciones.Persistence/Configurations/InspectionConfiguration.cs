using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlMediciones.Persistence.Configurations;

public sealed class TipoHabitacionConfiguration : IEntityTypeConfiguration<TipoHabitacion>
{
    public void Configure(EntityTypeBuilder<TipoHabitacion> builder)
    {
        builder.ToTable("TiposHabitacion");
        builder.HasKey(tipo => tipo.Id);
        builder.Property(tipo => tipo.Codigo).HasMaxLength(40).IsRequired();
        builder.Property(tipo => tipo.Nombre).HasMaxLength(100).IsRequired();
        builder.Property(tipo => tipo.CreatedAtUtc).IsRequired();
        builder.HasIndex(tipo => tipo.Codigo).IsUnique();
    }
}

public sealed class PuntoMedicionConfiguration : IEntityTypeConfiguration<PuntoMedicion>
{
    public void Configure(EntityTypeBuilder<PuntoMedicion> builder)
    {
        builder.ToTable("PuntosMedicion");
        builder.HasKey(punto => punto.Id);
        builder.Property(punto => punto.Codigo).HasMaxLength(40).IsRequired();
        builder.Property(punto => punto.Nombre).HasMaxLength(120).IsRequired();
        builder.Property(punto => punto.Tipo).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(punto => punto.Unidad).HasMaxLength(24).IsRequired();
        builder.Property(punto => punto.CreatedAtUtc).IsRequired();
        builder.HasIndex(punto => punto.Codigo).IsUnique();
        builder.HasIndex(punto => punto.TipoHabitacionId);
        builder.HasOne(punto => punto.TipoHabitacion)
            .WithMany()
            .HasForeignKey(punto => punto.TipoHabitacionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(punto => punto.Reglas)
            .WithOne(regla => regla.PuntoMedicion)
            .HasForeignKey(regla => regla.PuntoMedicionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class VersionNormativaConfiguration : IEntityTypeConfiguration<VersionNormativa>
{
    public void Configure(EntityTypeBuilder<VersionNormativa> builder)
    {
        builder.ToTable("VersionesNormativa");
        builder.HasKey(version => version.Id);
        builder.Property(version => version.Codigo).HasMaxLength(40).IsRequired();
        builder.Property(version => version.Nombre).HasMaxLength(160).IsRequired();
        builder.Property(version => version.Estado).HasConversion<string>().HasMaxLength(16).IsRequired();
        builder.Property(version => version.CreatedAtUtc).IsRequired();
        builder.HasIndex(version => version.Codigo).IsUnique();
        builder.HasIndex(version => new { version.VigenteDesde, version.VigenteHasta });
        builder.HasMany(version => version.Reglas)
            .WithOne(regla => regla.VersionNormativa)
            .HasForeignKey(regla => regla.VersionNormativaId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class ReglaNormativaConfiguration : IEntityTypeConfiguration<ReglaNormativa>
{
    public void Configure(EntityTypeBuilder<ReglaNormativa> builder)
    {
        builder.ToTable("ReglasNormativa");
        builder.HasKey(regla => regla.Id);
        builder.Property(regla => regla.Minimo).HasPrecision(12, 3).IsRequired();
        builder.Property(regla => regla.Unidad).HasMaxLength(24).IsRequired();
        builder.Property(regla => regla.CreatedAtUtc).IsRequired();
        builder.HasIndex(regla => new { regla.VersionNormativaId, regla.PuntoMedicionId }).IsUnique();
    }
}

public sealed class InspeccionConfiguration : IEntityTypeConfiguration<Inspeccion>
{
    public void Configure(EntityTypeBuilder<Inspeccion> builder)
    {
        builder.ToTable("Inspecciones");
        builder.HasKey(inspeccion => inspeccion.Id);
        builder.Property(inspeccion => inspeccion.TecnicoId).HasMaxLength(256).IsRequired();
        builder.Property(inspeccion => inspeccion.VersionNormativaCodigo).HasMaxLength(40).IsRequired();
        builder.Property(inspeccion => inspeccion.Estado).HasConversion<string>().HasMaxLength(20).IsRequired();
        builder.Property(inspeccion => inspeccion.Revision).IsConcurrencyToken();
        builder.Property(inspeccion => inspeccion.CreadaEnUtc).IsRequired();
        builder.Property(inspeccion => inspeccion.CreatedAtUtc).IsRequired();
        builder.HasIndex(inspeccion => new { inspeccion.ViviendaId, inspeccion.Fecha });
        builder.HasOne(inspeccion => inspeccion.Vivienda)
            .WithMany()
            .HasForeignKey(inspeccion => inspeccion.ViviendaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(inspeccion => inspeccion.VersionNormativa)
            .WithMany()
            .HasForeignKey(inspeccion => inspeccion.VersionNormativaId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasMany(inspeccion => inspeccion.Mediciones)
            .WithOne(medicion => medicion.Inspeccion)
            .HasForeignKey(medicion => medicion.InspeccionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class MedicionConfiguration : IEntityTypeConfiguration<Medicion>
{
    public void Configure(EntityTypeBuilder<Medicion> builder)
    {
        builder.ToTable("Mediciones");
        builder.HasKey(medicion => medicion.Id);
        builder.Property(medicion => medicion.CodigoPuntoAplicado).HasMaxLength(40).IsRequired();
        builder.Property(medicion => medicion.NombrePuntoAplicado).HasMaxLength(120).IsRequired();
        builder.Property(medicion => medicion.TipoPuntoAplicado).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(medicion => medicion.VersionNormativaAplicada).HasMaxLength(40).IsRequired();
        builder.Property(medicion => medicion.MinimoAplicado).HasPrecision(12, 3).IsRequired();
        builder.Property(medicion => medicion.UnidadAplicada).HasMaxLength(24).IsRequired();
        builder.Property(medicion => medicion.Valor).HasPrecision(12, 3);
        builder.Property(medicion => medicion.Observaciones).HasMaxLength(2000);
        builder.Property(medicion => medicion.ModificadaPor).HasMaxLength(256);
        builder.Property(medicion => medicion.CreatedAtUtc).IsRequired();
        builder.HasIndex(medicion => new { medicion.InspeccionId, medicion.HabitacionId, medicion.PuntoMedicionId })
            .IsUnique();
        builder.HasOne(medicion => medicion.Habitacion)
            .WithMany()
            .HasForeignKey(medicion => medicion.HabitacionId)
            .OnDelete(DeleteBehavior.Restrict);
        builder.HasOne(medicion => medicion.PuntoMedicion)
            .WithMany()
            .HasForeignKey(medicion => medicion.PuntoMedicionId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}

public sealed class AuditEntryConfiguration : IEntityTypeConfiguration<AuditEntry>
{
    public void Configure(EntityTypeBuilder<AuditEntry> builder)
    {
        builder.ToTable("Auditoria");
        builder.HasKey(entry => entry.Id);
        builder.Property(entry => entry.EntityType).HasMaxLength(80).IsRequired();
        builder.Property(entry => entry.ActorId).HasMaxLength(256).IsRequired();
        builder.Property(entry => entry.Action).HasMaxLength(40).IsRequired();
        builder.Property(entry => entry.Field).HasMaxLength(80).IsRequired();
        builder.Property(entry => entry.OldValue).HasMaxLength(4000);
        builder.Property(entry => entry.NewValue).HasMaxLength(4000);
        builder.Property(entry => entry.OccurredAtUtc).IsRequired();
        builder.Property(entry => entry.CreatedAtUtc).IsRequired();
        builder.HasIndex(entry => new { entry.EntityType, entry.EntityId, entry.OccurredAtUtc });
        builder.HasIndex(entry => new { entry.ActorId, entry.OccurredAtUtc });
    }
}

public sealed class SyncOperationConfiguration : IEntityTypeConfiguration<OperacionSincronizacion>
{
    public void Configure(EntityTypeBuilder<OperacionSincronizacion> builder)
    {
        builder.ToTable("OperacionesSincronizacion");
        builder.HasKey(operation => operation.Id);
        builder.Property(operation => operation.UserId).HasMaxLength(256).IsRequired();
        builder.Property(operation => operation.AppliedAtUtc).IsRequired();
        builder.Property(operation => operation.CreatedAtUtc).IsRequired();
        builder.HasIndex(operation => new { operation.UserId, operation.OperationId }).IsUnique();
        builder.HasIndex(operation => operation.InspectionId);
    }
}