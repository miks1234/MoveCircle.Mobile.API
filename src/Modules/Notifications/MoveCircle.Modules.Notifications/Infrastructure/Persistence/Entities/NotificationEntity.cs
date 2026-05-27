namespace MoveCircle.Modules.Notifications.Infrastructure.Persistence.Entities;

public sealed class NotificationEntity
{
    public Guid Id { get; set; }

    public Guid RecipientId { get; set; }

    public string Type { get; set; } = string.Empty;

    public string Title { get; set; } = string.Empty;

    public string Body { get; set; } = string.Empty;

    public string? DeepLink { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? ReadAtUtc { get; set; }

    public ICollection<NotificationDeliveryEntity> Deliveries { get; set; } = new List<NotificationDeliveryEntity>();
}
