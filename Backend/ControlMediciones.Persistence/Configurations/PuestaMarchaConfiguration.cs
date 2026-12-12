using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlMediciones.Persistence.Configurations;

public sealed class TareaPuestaMarchaConfiguration : IEntityTypeConfiguration<TareaPuestaMarcha>
{
    public void Configure(EntityTypeBuilder<TareaPuestaMarcha> builder)
    {
        builder.ToTable("TareasPuestaMarcha");
        builder.HasKey(tarea => tarea.Id);
        builder.Property(tarea => tarea.Clave).HasMaxLength(80).IsRequired();
        builder.Property(tarea => tarea.Completada).IsRequired();
        builder.Property(tarea => tarea.CreatedAtUtc).IsRequired();
        builder.HasIndex(tarea => new { tarea.ViviendaId, tarea.Clave }).IsUnique();
        builder.HasOne<Vivienda>()
            .WithMany()
            .HasForeignKey(tarea => tarea.ViviendaId)
            .OnDelete(DeleteBehavior.Cascade);
    }
}