namespace MoveCircle.Modules.Notifications.Application;

public sealed record CreateNotificationRequest(
    Guid RecipientId,
    string Type,
    string Title,
    string Body,
    string? DeepLink);
