namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

public sealed class UserTokenEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Purpose { get; set; } = string.Empty;

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? ConsumedAtUtc { get; set; }

    public UserAccountEntity User { get; set; } = null!;
}
