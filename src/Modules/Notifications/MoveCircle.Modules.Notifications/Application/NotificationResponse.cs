namespace MoveCircle.Modules.Notifications.Application;

public sealed record NotificationResponse(
    Guid Id,
    Guid RecipientId,
    string Type,
    string Title,
    string Body,
    string? DeepLink,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? ReadAtUtc);
