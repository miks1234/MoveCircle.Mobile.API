using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Posts.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Posts.Infrastructure.Persistence.Configurations;

internal sealed class PostMediaConfiguration : IEntityTypeConfiguration<PostMediaEntity>
{
    public void Configure(EntityTypeBuilder<PostMediaEntity> entity)
    {
        entity.ToTable("PostMedia");
        entity.HasKey(media => media.Id);

        entity.Property(media => media.BlobName)
            .IsRequired()
            .HasMaxLength(500);

        entity.Property(media => media.MediaType)
            .IsRequired()
            .HasMaxLength(40);

        entity.Property(media => media.FileName)
            .IsRequired()
            .HasMaxLength(260);

        entity.Property(media => media.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        entity.HasOne(media => media.Post)
            .WithMany(post => post.Media)
            .HasForeignKey(media => media.PostId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(media => new { media.PostId, media.CreatedAtUtc })
            .IsDescending(false, true)
            .HasDatabaseName("IX_PostMedia_PostId_CreatedAtUtc");
    }
}
