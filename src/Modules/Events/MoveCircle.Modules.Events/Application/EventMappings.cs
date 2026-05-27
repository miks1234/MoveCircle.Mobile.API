using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Application;

internal static class EventMappings
{
    public static EventResponse ToResponse(this Event appEvent, bool canViewProtectedDetails)
    {
        var canViewLocation = appEvent.ShowLocationBeforeJoin || canViewProtectedDetails;
        var canViewRoute = appEvent.ShowRouteBeforeJoin || canViewProtectedDetails;
        var canViewRecap = appEvent.ShowMediaBeforeJoin || canViewProtectedDetails;

        return new EventResponse(
            appEvent.Id,
            appEvent.OrganizerId,
            appEvent.Title,
            appEvent.Description,
            appEvent.Visibility,
            appEvent.GroupId,
            canViewLocation ? appEvent.LocationName : null,
            canViewLocation || canViewRoute,
            new EventSensitiveDetailsResponse(
                appEvent.ShowLocationBeforeJoin,
                appEvent.ShowRouteBeforeJoin,
                appEvent.ShowMediaBeforeJoin),
            ToRouteResponse(appEvent, canViewLocation, canViewRoute),
            canViewRecap ? ToRecapResponse(appEvent) : null,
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

    private static EventRouteResponse? ToRouteResponse(Event appEvent, bool canViewLocation, bool canViewRoute)
    {
        if ((!canViewLocation || appEvent.StartingLocation is null) &&
            (!canViewRoute || appEvent.RouteGeoJson is null))
        {
            return null;
        }

        return new EventRouteResponse(
            !canViewLocation || appEvent.StartingLocation is null ? null : new EventLocationResponse(
                appEvent.StartingLocation.Name,
                appEvent.StartingLocation.Latitude,
                appEvent.StartingLocation.Longitude,
                appEvent.StartingLocation.Address),
            canViewRoute ? appEvent.RouteGeoJson : null);
    }

    private static EventRecapResponse? ToRecapResponse(Event appEvent)
    {
        if (appEvent.RecapSummary is null ||
            appEvent.RecapCreatedAtUtc is null ||
            appEvent.RecapCreatedByUserId is null)
        {
            return null;
        }

        return new EventRecapResponse(
            appEvent.RecapSummary,
            appEvent.RecapDistanceKilometers,
            appEvent.RecapDurationMinutes,
            appEvent.RecapCreatedAtUtc.Value,
            appEvent.RecapCreatedByUserId.Value,
            appEvent.RecapUpdatedAtUtc);
    }
}
