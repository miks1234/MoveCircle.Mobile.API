using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Configurations;

internal sealed class PostCommentConfiguration : IEntityTypeConfiguration<PostCommentEntity>
{
    public void Configure(EntityTypeBuilder<PostCommentEntity> entity)
    {
        entity.ToTable("PostComments");
        entity.HasKey(comment => comment.Id);

        entity.Property(comment => comment.Body)
            .IsRequired()
            .HasMaxLength(2000);

        entity.Property(comment => comment.MentionedUserIdsJson)
            .HasMaxLength(1000);

        entity.Property(comment => comment.IsDeleted)
            .HasDefaultValue(false);

        entity.HasOne(comment => comment.Post)
            .WithMany(post => post.Comments)
            .HasForeignKey(comment => comment.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(comment => new { comment.PostId, comment.CreatedAtUtc })
            .HasDatabaseName("IX_PostComments_PostId_CreatedAtUtc");
    }
}
