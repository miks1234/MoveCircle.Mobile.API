using MoveCircle.Modules.Notifications.Domain;

namespace MoveCircle.Modules.Notifications.Application;

internal static class NotificationMappings
{
    public static NotificationResponse ToResponse(this Notification notification)
    {
        return new NotificationResponse(
            notification.Id,
            notification.RecipientId,
            notification.Type,
            notification.Title,
            notification.Body,
            notification.DeepLink,
            notification.CreatedAtUtc,
            notification.ReadAtUtc);
    }
}
