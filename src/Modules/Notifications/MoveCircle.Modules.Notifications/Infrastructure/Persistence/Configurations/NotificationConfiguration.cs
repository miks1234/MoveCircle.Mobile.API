using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Notifications.Infrastructure.Persistence.Configurations;

internal sealed class NotificationConfiguration : IEntityTypeConfiguration<NotificationEntity>
{
    public void Configure(EntityTypeBuilder<NotificationEntity> entity)
    {
        entity.ToTable("Notifications");
        entity.HasKey(notification => notification.Id);

        entity.Property(notification => notification.Type)
            .IsRequired()
            .HasMaxLength(64);

        entity.Property(notification => notification.Title)
            .IsRequired()
            .HasMaxLength(140);

        entity.Property(notification => notification.Body)
            .IsRequired()
            .HasMaxLength(500);

        entity.Property(notification => notification.DeepLink)
            .HasMaxLength(500);

        entity.HasIndex(notification => new { notification.RecipientId, notification.CreatedAtUtc })
            .HasDatabaseName("IX_Notifications_RecipientId_CreatedAtUtc");

        entity.HasIndex(notification => new { notification.RecipientId, notification.ReadAtUtc })
            .HasDatabaseName("IX_Notifications_RecipientId_ReadAtUtc");
    }
}
