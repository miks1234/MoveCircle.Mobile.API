using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Events.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Events.Infrastructure.Persistence.Configurations;

internal sealed class EventMediaConfiguration : IEntityTypeConfiguration<EventMediaEntity>
{
    public void Configure(EntityTypeBuilder<EventMediaEntity> entity)
    {
        entity.ToTable("EventMedia");
        entity.HasKey(media => media.Id);

        entity.Property(media => media.BlobName)
            .IsRequired()
            .HasMaxLength(500);

        entity.Property(media => media.MediaType)
            .IsRequired()
            .HasMaxLength(20);

        entity.Property(media => media.FileName)
            .IsRequired()
            .HasMaxLength(260);

        entity.Property(media => media.ContentType)
            .IsRequired()
            .HasMaxLength(100);

        entity.HasOne(media => media.Event)
            .WithMany(appEvent => appEvent.Media)
            .HasForeignKey(media => media.EventId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(media => new { media.EventId, media.CreatedAtUtc })
            .HasDatabaseName("IX_EventMedia_EventId_CreatedAtUtc");
    }
}
