using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Metadata.Builders;
using MoveCircle.Modules.Messaging.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Messaging.Infrastructure.Persistence.Configurations;

internal sealed class ChatConversationConfiguration : IEntityTypeConfiguration<ChatConversationEntity>
{
    public void Configure(EntityTypeBuilder<ChatConversationEntity> entity)
    {
        entity.ToTable("Conversations");
        entity.HasKey(conversation => conversation.Id);

        entity.Property(conversation => conversation.Status)
            .IsRequired()
            .HasMaxLength(40);

        entity.HasMany(conversation => conversation.Messages)
            .WithOne(message => message.Conversation)
            .HasForeignKey(message => message.ConversationId)
            .OnDelete(DeleteBehavior.Cascade);

        entity.HasIndex(conversation => new { conversation.ParticipantOneUserId, conversation.ParticipantTwoUserId })
            .IsUnique()
            .HasDatabaseName("UX_Conversations_Participants");

        entity.HasIndex(conversation => new { conversation.ParticipantOneUserId, conversation.Status, conversation.LastMessageAtUtc })
            .HasDatabaseName("IX_Conversations_ParticipantOne_Status_LastMessageAtUtc");

        entity.HasIndex(conversation => new { conversation.ParticipantTwoUserId, conversation.Status, conversation.LastMessageAtUtc })
            .HasDatabaseName("IX_Conversations_ParticipantTwo_Status_LastMessageAtUtc");

        entity.HasIndex(conversation => new { conversation.RecipientUserId, conversation.Status, conversation.RequestedAtUtc })
            .HasDatabaseName("IX_Conversations_Recipient_Status_RequestedAtUtc");
    }
}
