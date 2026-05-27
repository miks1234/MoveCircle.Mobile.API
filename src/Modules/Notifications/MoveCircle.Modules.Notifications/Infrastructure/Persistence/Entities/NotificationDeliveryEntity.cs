namespace MoveCircle.Modules.Notifications.Infrastructure.Persistence.Entities;

public sealed class NotificationDeliveryEntity
{
    public Guid Id { get; set; }
    public Guid NotificationId { get; set; }
    public string Channel { get; set; } = string.Empty;
    public string? Destination { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset? SentAtUtc { get; set; }
    public string? FailureReason { get; set; }
    public NotificationEntity Notification { get; set; } = null!;
}
