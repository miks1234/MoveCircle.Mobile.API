using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Groups.Infrastructure.Persistence.Configurations;

internal sealed class GroupMembershipConfiguration : IEntityTypeConfiguration<GroupMembershipEntity>
{
    public void Configure(EntityTypeBuilder<GroupMembershipEntity> entity)
    {
        entity.ToTable("GroupMemberships");
        entity.HasKey(membership => new { membership.GroupId, membership.UserId });

        entity.Property(membership => membership.Role)
            .IsRequired()
            .HasMaxLength(20);

        entity.Property(membership => membership.Status)
            .IsRequired()
            .HasMaxLength(20);

        entity.HasOne(membership => membership.Group)
            .WithMany(group => group.Memberships)
            .HasForeignKey(membership => membership.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(membership => new { membership.UserId, membership.Status })
            .HasDatabaseName("IX_GroupMemberships_UserId_Status");

        entity.HasIndex(membership => new { membership.GroupId, membership.Status })
            .HasDatabaseName("IX_GroupMemberships_GroupId_Status");
    }
}
