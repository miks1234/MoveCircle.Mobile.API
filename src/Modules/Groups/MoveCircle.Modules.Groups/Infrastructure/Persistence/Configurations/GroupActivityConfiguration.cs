using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Groups.Infrastructure.Persistence.Configurations;

internal sealed class GroupActivityConfiguration : IEntityTypeConfiguration<GroupActivityEntity>
{
    public void Configure(EntityTypeBuilder<GroupActivityEntity> entity)
    {
        entity.ToTable("GroupActivities");
        entity.HasKey(activity => new { activity.GroupId, activity.Activity });

        entity.Property(activity => activity.Activity)
            .IsRequired()
            .HasMaxLength(40);

        entity.HasOne(activity => activity.Group)
            .WithMany(group => group.Activities)
            .HasForeignKey(activity => activity.GroupId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(activity => activity.Activity)
            .HasDatabaseName("IX_GroupActivities_Activity");
    }
}
