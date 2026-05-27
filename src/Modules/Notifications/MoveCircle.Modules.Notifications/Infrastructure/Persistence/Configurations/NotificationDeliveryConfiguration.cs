using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Notifications.Infrastructure.Persistence.Configurations;

internal sealed class NotificationDeliveryConfiguration : IEntityTypeConfiguration<NotificationDeliveryEntity>
{
    public void Configure(EntityTypeBuilder<NotificationDeliveryEntity> entity)
    {
        entity.ToTable("NotificationDeliveries");
        entity.HasKey(delivery => delivery.Id);
        entity.Property(delivery => delivery.Channel).IsRequired().HasMaxLength(20);
        entity.Property(delivery => delivery.Destination).HasMaxLength(500);
        entity.Property(delivery => delivery.Status).IsRequired().HasMaxLength(20);
        entity.Property(delivery => delivery.FailureReason).HasMaxLength(1000);
        entity.HasOne(delivery => delivery.Notification)
            .WithMany(notification => notification.Deliveries)
            .HasForeignKey(delivery => delivery.NotificationId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(delivery => new { delivery.NotificationId, delivery.Channel })
            .HasDatabaseName("IX_NotificationDeliveries_NotificationId_Channel");
    }
}
