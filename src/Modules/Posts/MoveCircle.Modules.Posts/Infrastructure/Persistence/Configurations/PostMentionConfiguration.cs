using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Configurations;

internal sealed class PostMentionConfiguration : IEntityTypeConfiguration<PostMentionEntity>
{
    public void Configure(EntityTypeBuilder<PostMentionEntity> entity)
    {
        entity.ToTable("PostMentions");
        entity.HasKey(mention => new { mention.PostId, mention.MentionedUserId });

        entity.HasOne(mention => mention.Post)
            .WithMany(post => post.Mentions)
            .HasForeignKey(mention => mention.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(mention => mention.MentionedUserId)
            .HasDatabaseName("IX_PostMentions_MentionedUserId");
    }
}
