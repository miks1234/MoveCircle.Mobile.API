using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Configurations;

internal sealed class UserFollowConfiguration : IEntityTypeConfiguration<UserFollowEntity>
{
    public void Configure(EntityTypeBuilder<UserFollowEntity> entity)
    {
        entity.ToTable("UserFollows", table =>
        {
            table.HasCheckConstraint(
                "CK_UserFollows_CannotFollowSelf",
                "[FollowerUserId] <> [FollowedUserId]");
        });
        entity.HasKey(follow => new { follow.FollowerUserId, follow.FollowedUserId });

        entity.HasOne(follow => follow.Follower)
            .WithMany(user => user.Following)
            .HasForeignKey(follow => follow.FollowerUserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasOne(follow => follow.Followed)
            .WithMany(user => user.Followers)
            .HasForeignKey(follow => follow.FollowedUserId)
            .OnDelete(DeleteBehavior.Restrict);

        entity.HasIndex(follow => new { follow.FollowerUserId, follow.CreatedAtUtc })
            .HasDatabaseName("IX_UserFollows_FollowerUserId_CreatedAtUtc");

        entity.HasIndex(follow => new { follow.FollowedUserId, follow.CreatedAtUtc })
            .HasDatabaseName("IX_UserFollows_FollowedUserId_CreatedAtUtc");
    }
}
