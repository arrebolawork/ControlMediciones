using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlMediciones.Persistence.Configurations;

public sealed class NotaObraConfiguration : IEntityTypeConfiguration<NotaObra>
{
    public void Configure(EntityTypeBuilder<NotaObra> builder)
    {
        builder.ToTable("NotasObra");
        builder.HasKey(nota => nota.Id);
        builder.Property(nota => nota.AutorId).HasMaxLength(256).IsRequired();
        builder.Property(nota => nota.Autor).HasMaxLength(256).IsRequired();
        builder.Property(nota => nota.Contenido).HasMaxLength(2000).IsRequired();
        builder.Property(nota => nota.CreatedAtUtc).IsRequired();
        builder.HasIndex(nota => new { nota.ObraId, nota.CreatedAtUtc });
        builder.HasOne<Obra>()
            .WithMany()
            .HasForeignKey(nota => nota.ObraId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}