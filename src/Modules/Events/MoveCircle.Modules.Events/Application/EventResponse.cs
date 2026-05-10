using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Application;

public sealed record EventLocationResponse(
    string Name,
    decimal? Latitude,
    decimal? Longitude,
    string? Address);

public sealed record EventRouteResponse(
    EventLocationResponse? StartingLocation,
    string? RouteGeoJson);

public sealed record EventResponse(
    Guid Id,
    Guid OrganizerId,
    string Title,
    string? Description,
    EventVisibility Visibility,
    Guid? GroupId,
    string? LocationName,
    bool RouteDetailsVisible,
    EventRouteResponse? Route,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int? Capacity,
    int ParticipantCount,
    DateTimeOffset CreatedAtUtc,
    bool IsCancelled);
