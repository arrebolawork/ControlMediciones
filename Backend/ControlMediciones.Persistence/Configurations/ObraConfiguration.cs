using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlMediciones.Persistence.Configurations;

public sealed class ObraConfiguration : IEntityTypeConfiguration<Obra>
{
    public void Configure(EntityTypeBuilder<Obra> builder)
    {
        builder.ToTable("Obras");
        builder.HasKey(obra => obra.Id);
        builder.Property(obra => obra.Nombre).HasMaxLength(160).IsRequired();
        builder.Property(obra => obra.Cliente).HasMaxLength(160);
        builder.Property(obra => obra.Direccion).HasMaxLength(300);
        builder.Property(obra => obra.Estado).HasConversion<string>().HasMaxLength(24).IsRequired();
        builder.Property(obra => obra.Observaciones).HasMaxLength(2000);
        builder.Property(obra => obra.CreatedAtUtc).IsRequired();
        builder.HasIndex(obra => obra.Estado);
        builder.HasIndex(obra => obra.FechaLimiteEntrega);
        builder.HasMany(obra => obra.Portales)
            .WithOne(portal => portal.Obra)
            .HasForeignKey(portal => portal.ObraId)
            .OnDelete(DeleteBehavior.Restrict);
    }
}