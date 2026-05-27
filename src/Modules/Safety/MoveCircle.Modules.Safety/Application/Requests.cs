namespace MoveCircle.Modules.Safety.Application;

public sealed record StartLocationShareRequest(
    Guid RecipientUserId,
    int DurationMinutes);

public sealed record AddLocationUpdateRequest(
    decimal Latitude,
    decimal Longitude,
    decimal? AccuracyMeters,
    int? BatteryPercent);
