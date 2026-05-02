using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Application;

public sealed record EventResponse(
    Guid Id,
    Guid OrganizerId,
    string Title,
    string? Description,
    EventVisibility Visibility,
    Guid? GroupId,
    string? LocationName,
    DateTimeOffset StartsAtUtc,
    DateTimeOffset EndsAtUtc,
    int? Capacity,
    int ParticipantCount,
    DateTimeOffset CreatedAtUtc,
    bool IsCancelled);
