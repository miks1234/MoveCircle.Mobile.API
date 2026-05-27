namespace MoveCircle.Modules.Notifications.Infrastructure.Persistence.Entities;

public sealed class PushDeviceRegistrationEntity
{
    public Guid Id { get; set; }
    public Guid UserId { get; set; }
    public string DeviceTokenHash { get; set; } = string.Empty;
    public string DeviceToken { get; set; } = string.Empty;
    public string Platform { get; set; } = string.Empty;
    public DateTimeOffset RegisteredAtUtc { get; set; }
    public DateTimeOffset? LastSeenAtUtc { get; set; }
    public bool IsRevoked { get; set; }
}
