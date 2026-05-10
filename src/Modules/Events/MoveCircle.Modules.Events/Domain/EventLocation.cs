namespace MoveCircle.Modules.Events.Domain;

public sealed record EventLocation(
    string Name,
    decimal? Latitude,
    decimal? Longitude,
    string? Address);
