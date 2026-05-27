using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Advertising.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Advertising.Infrastructure.Persistence.Configurations;

internal sealed class AdvertisementConfiguration : IEntityTypeConfiguration<AdvertisementEntity>
{
    public void Configure(EntityTypeBuilder<AdvertisementEntity> entity)
    {
        entity.ToTable("Advertisements");
        entity.HasKey(advertisement => advertisement.Id);

        entity.Property(advertisement => advertisement.Kind).IsRequired().HasMaxLength(40);
        entity.Property(advertisement => advertisement.Status).IsRequired().HasMaxLength(20);
        entity.Property(advertisement => advertisement.Title).IsRequired().HasMaxLength(160);
        entity.Property(advertisement => advertisement.Description).HasMaxLength(2000);
        entity.Property(advertisement => advertisement.BusinessName).HasMaxLength(160);
        entity.Property(advertisement => advertisement.OfferDetails).HasMaxLength(1000);
        entity.Property(advertisement => advertisement.RedemptionInstructions).HasMaxLength(1000);
        entity.Property(advertisement => advertisement.TargetActivities).HasMaxLength(500);
        entity.Property(advertisement => advertisement.ImageUrl).HasMaxLength(1000);
        entity.Property(advertisement => advertisement.ClickThroughUrl).HasMaxLength(1000);

        entity.HasIndex(advertisement => new { advertisement.Status, advertisement.StartsAtUtc, advertisement.EndsAtUtc })
            .HasDatabaseName("IX_Advertisements_Status_Schedule");
        entity.HasIndex(advertisement => advertisement.CreatedByUserId)
            .HasDatabaseName("IX_Advertisements_CreatedByUserId");
    }
}
