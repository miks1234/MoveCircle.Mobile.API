namespace MoveCircle.Modules.Users.Application;

public sealed record UserSessionResponse(
    Guid Id,
    Guid UserId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? RevokedAtUtc,
    bool IsCurrent);
