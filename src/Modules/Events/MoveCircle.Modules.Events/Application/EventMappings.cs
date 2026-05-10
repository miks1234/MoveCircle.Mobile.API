using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Application;

internal static class EventMappings
{
    public static EventResponse ToResponse(this Event appEvent, bool canViewRouteDetails)
    {
        return new EventResponse(
            appEvent.Id,
            appEvent.OrganizerId,
            appEvent.Title,
            appEvent.Description,
            appEvent.Visibility,
            appEvent.GroupId,
            canViewRouteDetails ? appEvent.LocationName : null,
            canViewRouteDetails,
            canViewRouteDetails ? ToRouteResponse(appEvent) : null,
            appEvent.StartsAtUtc,
            appEvent.EndsAtUtc,
            appEvent.Capacity,
            appEvent.ParticipantCount,
            appEvent.CreatedAtUtc,
            appEvent.IsCancelled);
    }

    public static EventLocation ToDomain(this EventLocationRequest request)
    {
        return new EventLocation(
            request.Name,
            request.Latitude,
            request.Longitude,
            request.Address);
    }

    private static EventRouteResponse? ToRouteResponse(Event appEvent)
    {
        if (appEvent.StartingLocation is null && appEvent.RouteGeoJson is null)
        {
            return null;
        }

        return new EventRouteResponse(
            appEvent.StartingLocation is null ? null : new EventLocationResponse(
                appEvent.StartingLocation.Name,
                appEvent.StartingLocation.Latitude,
                appEvent.StartingLocation.Longitude,
                appEvent.StartingLocation.Address),
            appEvent.RouteGeoJson);
    }
}
