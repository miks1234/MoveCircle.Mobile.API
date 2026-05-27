namespace MoveCircle.Modules.Safety.Infrastructure.Persistence.Entities;

public sealed class LocationShareEntity
{
    public Guid Id { get; set; }
    public Guid OwnerUserId { get; set; }
    public Guid RecipientUserId { get; set; }
    public DateTimeOffset CreatedAtUtc { get; set; }
    public DateTimeOffset ExpiresAtUtc { get; set; }
    public DateTimeOffset? EndedAtUtc { get; set; }
    public ICollection<LocationUpdateEntity> Updates { get; set; } = new List<LocationUpdateEntity>();
}
