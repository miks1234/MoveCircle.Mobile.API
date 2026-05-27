using MoveCircle.Modules.Notifications.Domain;

namespace MoveCircle.Modules.Notifications.Application;

public sealed record CreateNotificationRequest(
    Guid RecipientId,
    string Type,
    string Title,
    string Body,
    string? DeepLink,
    IReadOnlyCollection<NotificationChannel>? Channels);

public sealed record RegisterPushDeviceRequest(
    string DeviceToken,
    string Platform);
