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

        entity.Property(post => post.IsDeleted)
            .HasDefaultValue(false);

        entity.HasIndex(post => new { post.AuthorId, post.CreatedAtUtc })
            .HasDatabaseName("IX_Posts_AuthorId_CreatedAtUtc");
    }
}
