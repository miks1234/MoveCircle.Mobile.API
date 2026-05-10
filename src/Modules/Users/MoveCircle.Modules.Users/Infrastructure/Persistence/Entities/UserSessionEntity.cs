namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

public sealed class UserSessionEntity
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string TokenHash { get; set; } = string.Empty;

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset ExpiresAtUtc { get; set; }

    public DateTimeOffset? RevokedAtUtc { get; set; }

    public UserAccountEntity User { get; set; } = null!;
}
