using ControlMediciones.Domain;
using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;

namespace ControlMediciones.Persistence.Configurations;

public sealed class NotificationConfiguration : IEntityTypeConfiguration<Notificacion>
{
    public void Configure(EntityTypeBuilder<Notificacion> builder)
    {
        builder.ToTable("Notificaciones");
        builder.HasKey(notification => notification.Id);
        builder.Property(notification => notification.UsuarioId).HasMaxLength(256).IsRequired();
        builder.Property(notification => notification.Clave).HasMaxLength(160).IsRequired();
        builder.Property(notification => notification.Tipo).HasConversion<string>().HasMaxLength(32).IsRequired();
        builder.Property(notification => notification.Titulo).HasMaxLength(160).IsRequired();
        builder.Property(notification => notification.Mensaje).HasMaxLength(1000).IsRequired();
        builder.Property(notification => notification.Ruta).HasMaxLength(500).IsRequired();
        builder.Property(notification => notification.CreadaEnUtc).IsRequired();
        builder.Property(notification => notification.CreadaEnUtcTicks).IsRequired();
        builder.Property(notification => notification.CreatedAtUtc).IsRequired();
        builder.HasIndex(notification => new { notification.UsuarioId, notification.Clave }).IsUnique();
        builder.HasIndex(notification => new { notification.UsuarioId, notification.LeidaEnUtc, notification.CreadaEnUtcTicks });
    }
}