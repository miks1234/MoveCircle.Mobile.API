using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Configurations;

internal sealed class PostReactionConfiguration : IEntityTypeConfiguration<PostReactionEntity>
{
    public void Configure(EntityTypeBuilder<PostReactionEntity> entity)
    {
        entity.ToTable("PostReactions");
        entity.HasKey(reaction => new { reaction.PostId, reaction.UserId });

        entity.Property(reaction => reaction.ReactionType)
            .IsRequired()
            .HasMaxLength(40);

        entity.HasOne(reaction => reaction.Post)
            .WithMany(post => post.Reactions)
            .HasForeignKey(reaction => reaction.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(reaction => new { reaction.PostId, reaction.ReactionType })
            .HasDatabaseName("IX_PostReactions_PostId_ReactionType");
    }
}
