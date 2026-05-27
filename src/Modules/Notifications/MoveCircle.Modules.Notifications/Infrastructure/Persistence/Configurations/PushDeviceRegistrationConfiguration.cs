using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Notifications.Infrastructure.Persistence.Configurations;

internal sealed class PushDeviceRegistrationConfiguration : IEntityTypeConfiguration<PushDeviceRegistrationEntity>
{
    public void Configure(EntityTypeBuilder<PushDeviceRegistrationEntity> entity)
    {
        entity.ToTable("PushDeviceRegistrations");
        entity.HasKey(device => device.Id);
        entity.Property(device => device.DeviceTokenHash).IsRequired().HasMaxLength(128);
        entity.Property(device => device.DeviceToken).IsRequired().HasMaxLength(2000);
        entity.Property(device => device.Platform).IsRequired().HasMaxLength(40);
        entity.Property(device => device.IsRevoked).HasDefaultValue(false);
        entity.HasIndex(device => device.DeviceTokenHash)
            .IsUnique()
            .HasDatabaseName("IX_PushDeviceRegistrations_DeviceTokenHash");
        entity.HasIndex(device => new { device.UserId, device.IsRevoked })
            .HasDatabaseName("IX_PushDeviceRegistrations_UserId_IsRevoked");
    }
}
