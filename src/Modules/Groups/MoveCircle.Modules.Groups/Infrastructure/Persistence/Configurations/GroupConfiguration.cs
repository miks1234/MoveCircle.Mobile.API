using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Groups.Infrastructure.Persistence.Configurations;

internal sealed class GroupConfiguration : IEntityTypeConfiguration<GroupEntity>
{
    public void Configure(EntityTypeBuilder<GroupEntity> entity)
    {
        entity.ToTable("Groups");
        entity.HasKey(group => group.Id);

        entity.Property(group => group.Name)
            .IsRequired()
            .HasMaxLength(120);

        entity.Property(group => group.Description)
            .HasMaxLength(1000);

        entity.Property(group => group.Kind)
            .IsRequired()
            .HasMaxLength(32)
            .HasDefaultValue("Community");

        entity.Property(group => group.JoinPolicy)
            .IsRequired()
            .HasMaxLength(32);

        entity.Property(group => group.ProfileImageBlobName)
            .HasMaxLength(500);

        entity.Property(group => group.ProfileImageFileName)
            .HasMaxLength(260);

        entity.Property(group => group.ProfileImageContentType)
            .HasMaxLength(100);

        entity.HasIndex(group => group.Name)
            .HasDatabaseName("IX_Groups_Name");

        entity.HasIndex(group => group.CreatedByUserId)
            .HasDatabaseName("IX_Groups_CreatedByUserId");
    }
}
