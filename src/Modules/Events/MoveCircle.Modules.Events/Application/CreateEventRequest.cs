using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Application;

public sealed record EventLocationRequest(
    string Name,
    decimal? Latitude,
    decimal? Longitude,
    string? Address);

public sealed record CreateEventRequest(
    string Title,
    string? Description,
    EventVisibility Visibility,
    Guid? GroupId,
    string? LocationName,
    EventLocationRequest? StartingLocation,
    string? RouteGeoJson,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int? Capacity);
