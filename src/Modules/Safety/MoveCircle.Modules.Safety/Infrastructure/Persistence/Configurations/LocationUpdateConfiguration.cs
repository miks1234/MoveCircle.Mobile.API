using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Safety.Infrastructure.Persistence.Configurations;

internal sealed class LocationUpdateConfiguration : IEntityTypeConfiguration<LocationUpdateEntity>
{
    public void Configure(EntityTypeBuilder<LocationUpdateEntity> entity)
    {
        entity.ToTable("LocationUpdates");
        entity.HasKey(update => update.Id);
        entity.Property(update => update.Latitude).HasPrecision(9, 6);
        entity.Property(update => update.Longitude).HasPrecision(9, 6);
        entity.Property(update => update.AccuracyMeters).HasPrecision(8, 2);
        entity.HasOne(update => update.Share)
            .WithMany(share => share.Updates)
            .HasForeignKey(update => update.ShareId)
            .OnDelete(DeleteBehavior.Cascade);
        entity.HasIndex(update => new { update.ShareId, update.CreatedAtUtc })
            .HasDatabaseName("IX_LocationUpdates_ShareId_CreatedAtUtc");
    }
}
