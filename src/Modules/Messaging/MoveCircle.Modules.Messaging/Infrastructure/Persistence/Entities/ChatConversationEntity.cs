namespace MoveCircle.Modules.Messaging.Infrastructure.Persistence.Entities;

public sealed class ChatConversationEntity
{
    public Guid Id { get; set; }

    public Guid ParticipantOneUserId { get; set; }

    public Guid ParticipantTwoUserId { get; set; }

    public Guid RequestedByUserId { get; set; }

    public Guid RecipientUserId { get; set; }

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset RequestedAtUtc { get; set; }

    public DateTimeOffset? ApprovedAtUtc { get; set; }

    public Guid? ApprovedByUserId { get; set; }

    public DateTimeOffset? RejectedAtUtc { get; set; }

    public Guid? RejectedByUserId { get; set; }

    public DateTimeOffset? LastMessageAtUtc { get; set; }

    public ICollection<ChatMessageEntity> Messages { get; set; } = new List<ChatMessageEntity>();
}
