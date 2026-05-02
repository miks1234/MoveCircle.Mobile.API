using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Application;

internal static class EventMappings
{
    public static EventResponse ToResponse(this Event appEvent)
    {
        return new EventResponse(
            appEvent.Id,
            appEvent.OrganizerId,
            appEvent.Title,
            appEvent.Description,
            appEvent.Visibility,
            appEvent.GroupId,
            appEvent.LocationName,
            appEvent.StartsAtUtc,
            appEvent.EndsAtUtc,
            appEvent.Capacity,
            appEvent.ParticipantCount,
            appEvent.CreatedAtUtc,
            appEvent.IsCancelled);
    }
}
