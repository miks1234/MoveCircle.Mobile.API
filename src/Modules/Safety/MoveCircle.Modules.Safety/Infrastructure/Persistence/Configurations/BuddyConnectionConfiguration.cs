using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Safety.Infrastructure.Persistence.Configurations;

internal sealed class BuddyConnectionConfiguration : IEntityTypeConfiguration<BuddyConnectionEntity>
{
    public void Configure(EntityTypeBuilder<BuddyConnectionEntity> entity)
    {
        entity.ToTable("BuddyConnections");
        entity.HasKey(connection => new { connection.UserId, connection.BuddyUserId });
        entity.Property(connection => connection.Status).IsRequired().HasMaxLength(20);
        entity.HasIndex(connection => new { connection.BuddyUserId, connection.Status })
            .HasDatabaseName("IX_BuddyConnections_BuddyUserId_Status");
    }
}
