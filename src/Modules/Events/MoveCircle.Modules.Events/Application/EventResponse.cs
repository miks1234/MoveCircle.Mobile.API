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

public sealed record EventSensitiveDetailsResponse(
    bool ShowLocationBeforeJoin,
    bool ShowRouteBeforeJoin,
    bool ShowMediaBeforeJoin);

public sealed record EventRecapResponse(
    string Summary,
    decimal? DistanceKilometers,
    int? DurationMinutes,
    DateTimeOffset CreatedAtUtc,
    Guid CreatedByUserId,
    DateTimeOffset? UpdatedAtUtc);

public sealed record EventResponse(
    Guid Id,
    Guid OrganizerId,
    string Title,
    string? Description,
    EventVisibility Visibility,
    Guid? GroupId,
    string? LocationName,
    bool RouteDetailsVisible,
    EventSensitiveDetailsResponse SensitiveDetails,
    EventRouteResponse? Route,
    EventRecapResponse? Recap,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int? Capacity,
    int ParticipantCount,
    DateTimeOffset CreatedAtUtc,
    bool IsCancelled);

public sealed record EventJoinRequestResponse(
    Guid EventId,
    Guid UserId,
    EventParticipantStatus Status,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset JoinedAtUtc,
    DateTimeOffset? RespondedAtUtc,
    Guid? RespondedByUserId);

public sealed record JoinEventResponse(
    Guid EventId,
    Guid UserId,
    EventParticipantStatus Status,
    string Message);

public sealed record UpsertEventRecapRequest(
    string Summary,
    decimal? DistanceKilometers,
    int? DurationMinutes);
