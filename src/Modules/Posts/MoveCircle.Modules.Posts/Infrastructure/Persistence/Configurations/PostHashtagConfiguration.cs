using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Configurations;

internal sealed class PostHashtagConfiguration : IEntityTypeConfiguration<PostHashtagEntity>
{
    public void Configure(EntityTypeBuilder<PostHashtagEntity> entity)
    {
        entity.ToTable("PostHashtags");
        entity.HasKey(hashtag => new { hashtag.PostId, hashtag.Tag });

        entity.Property(hashtag => hashtag.Tag)
            .IsRequired()
            .HasMaxLength(40);

        entity.HasOne(hashtag => hashtag.Post)
            .WithMany(post => post.Hashtags)
            .HasForeignKey(hashtag => hashtag.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(hashtag => hashtag.Tag)
            .HasDatabaseName("IX_PostHashtags_Tag");
    }
}
