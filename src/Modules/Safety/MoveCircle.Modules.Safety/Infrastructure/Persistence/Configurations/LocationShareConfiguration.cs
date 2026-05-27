using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Safety.Infrastructure.Persistence.Configurations;

internal sealed class LocationShareConfiguration : IEntityTypeConfiguration<LocationShareEntity>
{
    public void Configure(EntityTypeBuilder<LocationShareEntity> entity)
    {
        entity.ToTable("LocationShares");
        entity.HasKey(share => share.Id);
        entity.HasIndex(share => new { share.OwnerUserId, share.ExpiresAtUtc })
            .HasDatabaseName("IX_LocationShares_OwnerUserId_ExpiresAtUtc");
        entity.HasIndex(share => new { share.RecipientUserId, share.ExpiresAtUtc })
            .HasDatabaseName("IX_LocationShares_RecipientUserId_ExpiresAtUtc");
    }
}
