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

public sealed record PushDeviceRegistrationResponse(
    Guid Id,
    Guid UserId,
    string Platform,
    DateTimeOffset RegisteredAtUtc,
    DateTimeOffset? LastSeenAtUtc);
