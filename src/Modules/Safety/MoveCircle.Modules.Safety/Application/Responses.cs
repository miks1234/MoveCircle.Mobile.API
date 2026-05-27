namespace MoveCircle.Modules.Safety.Application;

public sealed record BuddyConnectionResponse(
    Guid UserId,
    Guid BuddyUserId,
    string Status,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? RespondedAtUtc);

public sealed record LocationShareResponse(
    Guid Id,
    Guid OwnerUserId,
    Guid RecipientUserId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset ExpiresAtUtc,
    DateTimeOffset? EndedAtUtc,
    bool IsActive);

public sealed record LocationUpdateResponse(
    Guid Id,
    Guid ShareId,
    decimal Latitude,
    decimal Longitude,
    decimal? AccuracyMeters,
    int? BatteryPercent,
    DateTimeOffset CreatedAtUtc);
