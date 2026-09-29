using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Configurations;

internal sealed class PostConfiguration : IEntityTypeConfiguration<PostEntity>
{
    public void Configure(EntityTypeBuilder<PostEntity> entity)
    {
        entity.ToTable("Posts");
        entity.HasKey(post => post.Id);

        entity.Property(post => post.Body)
            .IsRequired()
            .HasMaxLength(2000);

        entity.Property(post => post.Visibility)
            .IsRequired()
            .HasMaxLength(40)
            .HasDefaultValue("Public");

        entity.Property(post => post.IsDeleted)
            .HasDefaultValue(false);

        entity.HasIndex(post => new { post.AuthorId, post.CreatedAtUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Posts_AuthorId_CreatedAtUtc");

        entity.HasIndex(post => new { post.Visibility, post.CreatedAtUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Posts_Visibility_CreatedAtUtc");

        entity.HasIndex(post => new { post.GroupId, post.CreatedAtUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Posts_GroupId_CreatedAtUtc");

        entity.HasIndex(post => new { post.EventId, post.CreatedAtUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_Posts_EventId_CreatedAtUtc");
    }
}
