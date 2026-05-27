namespace MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;

public sealed class BuddyConnectionEntity
{
    public Guid UserId { get; set; }
    public Guid BuddyUserId { get; set; }
    public string Status { get; set; } = string.Empty;
    public DateTimeOffset RequestedAtUtc { get; set; }
    public DateTimeOffset? RespondedAtUtc { get; set; }
}
