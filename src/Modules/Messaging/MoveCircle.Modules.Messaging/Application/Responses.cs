using MoveCircle.Modules.Messaging.Domain;

namespace MoveCircle.Modules.Messaging.Application;

public sealed record ChatConversationResponse(
    Guid Id,
    Guid OtherUserId,
    IReadOnlyCollection<Guid> ParticipantUserIds,
    ChatConversationStatus Status,
    Guid RequestedByUserId,
    Guid RecipientUserId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? ApprovedAtUtc,
    DateTimeOffset? RejectedAtUtc,
    DateTimeOffset? LastMessageAtUtc,
    string? LastMessageBody,
    bool RequiresApprovalFromCurrentUser,
    bool WaitingForApprovalByOtherUser);

public sealed record ChatMessageResponse(
    Guid Id,
    Guid ConversationId,
    Guid SenderUserId,
    string Body,
    DateTimeOffset SentAtUtc);
