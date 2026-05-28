namespace MoveCircle.Modules.Messaging.Infrastructure.Persistence.Entities;

public sealed class ChatMessageEntity
{
    public Guid Id { get; set; }

    public Guid ConversationId { get; set; }

    public Guid SenderUserId { get; set; }

    public string Body { get; set; } = string.Empty;

    public DateTimeOffset SentAtUtc { get; set; }

    public ChatConversationEntity Conversation { get; set; } = null!;
}
