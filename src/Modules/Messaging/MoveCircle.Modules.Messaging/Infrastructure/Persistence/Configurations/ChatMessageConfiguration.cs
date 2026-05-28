using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Messaging.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Messaging.Infrastructure.Persistence.Configurations;

internal sealed class ChatMessageConfiguration : IEntityTypeConfiguration<ChatMessageEntity>
{
    public void Configure(EntityTypeBuilder<ChatMessageEntity> entity)
    {
        entity.ToTable("Messages");
        entity.HasKey(message => message.Id);

        entity.Property(message => message.Body)
            .IsRequired()
            .HasMaxLength(4000);

        entity.HasIndex(message => new { message.ConversationId, message.SentAtUtc })
            .HasDatabaseName("IX_Messages_ConversationId_SentAtUtc");

        entity.HasIndex(message => new { message.SenderUserId, message.SentAtUtc })
            .HasDatabaseName("IX_Messages_SenderUserId_SentAtUtc");
    }
}
