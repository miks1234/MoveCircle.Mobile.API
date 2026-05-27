using MoveCircle.SharedKernel.Domain;

namespace MoveCircle.Modules.Events.Domain;

public sealed class Event : Entity<Guid>
{
    private const int MaxDescriptionLength = 2_000;
    private const int MaxLocationNameLength = 160;
    private const int MaxRouteGeoJsonLength = 15_000;
    private const int MaxStartingLocationAddressLength = 300;
    private const int MaxStartingLocationNameLength = 160;
    private const int MaxTitleLength = 120;

    private Event(
        Guid id,
        Guid organizerId,
        string title,
        string? description,
        EventVisibility visibility,
        Guid? groupId,
        string? locationName,
        EventLocation? startingLocation,
        string? routeGeoJson,
        bool showLocationBeforeJoin,
        bool showRouteBeforeJoin,
        bool showMediaBeforeJoin,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        int? capacity,
        DateTimeOffset createdAtUtc,
        int participantCount,
        bool isCancelled,
        string? recapSummary,
        decimal? recapDistanceKilometers,
        int? recapDurationMinutes,
        DateTimeOffset? recapCreatedAtUtc,
        Guid? recapCreatedByUserId,
        DateTimeOffset? recapUpdatedAtUtc)
        : base(id)
    {
        OrganizerId = organizerId;
        Title = title;
        Description = description;
        Visibility = visibility;
        GroupId = groupId;
        LocationName = locationName;
        StartingLocation = startingLocation;
        RouteGeoJson = routeGeoJson;
        ShowLocationBeforeJoin = showLocationBeforeJoin;
        ShowRouteBeforeJoin = showRouteBeforeJoin;
        ShowMediaBeforeJoin = showMediaBeforeJoin;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        Capacity = capacity;
        CreatedAtUtc = createdAtUtc;
        ParticipantCount = participantCount;
        IsCancelled = isCancelled;
        RecapSummary = recapSummary;
        RecapDistanceKilometers = recapDistanceKilometers;
        RecapDurationMinutes = recapDurationMinutes;
        RecapCreatedAtUtc = recapCreatedAtUtc;
        RecapCreatedByUserId = recapCreatedByUserId;
        RecapUpdatedAtUtc = recapUpdatedAtUtc;
    }

    public Guid OrganizerId { get; }

    public string Title { get; }

    public string? Description { get; }

    public EventVisibility Visibility { get; }

    public Guid? GroupId { get; }

    public string? LocationName { get; }

    public EventLocation? StartingLocation { get; }

    public string? RouteGeoJson { get; }

    public bool ShowLocationBeforeJoin { get; }

    public bool ShowRouteBeforeJoin { get; }

    public bool ShowMediaBeforeJoin { get; }

    public DateTimeOffset StartsAtUtc { get; }

    public DateTimeOffset EndsAtUtc { get; }

    public int? Capacity { get; }

    public int ParticipantCount { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public bool IsCancelled { get; }

    public string? RecapSummary { get; }

    public decimal? RecapDistanceKilometers { get; }

    public int? RecapDurationMinutes { get; }

    public DateTimeOffset? RecapCreatedAtUtc { get; }

    public Guid? RecapCreatedByUserId { get; }

    public DateTimeOffset? RecapUpdatedAtUtc { get; }

    public static Event Create(
        Guid organizerId,
        string title,
        string? description,
        EventVisibility visibility,
        Guid? groupId,
        string? locationName,
        EventLocation? startingLocation,
        string? routeGeoJson,
        bool? showLocationBeforeJoin,
        bool? showRouteBeforeJoin,
        bool? showMediaBeforeJoin,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        int? capacity,
        DateTimeOffset createdAtUtc)
    {
        if (organizerId == Guid.Empty)
        {
            throw new ArgumentException("Organizer id is required.", nameof(organizerId));
        }

        ValidateSchedule(startsAtUtc, endsAtUtc);
        ValidateCapacity(capacity);
        ValidateVisibility(visibility, groupId);
        ValidateRoute(startingLocation, routeGeoJson);
        var defaultShowBeforeJoin = visibility is EventVisibility.Public;

        return new Event(
            Guid.CreateVersion7(),
            organizerId,
            NormalizeRequired(title, nameof(title), MaxTitleLength),
            NormalizeOptional(description, nameof(description), MaxDescriptionLength),
            visibility,
            groupId,
            NormalizeOptional(locationName, nameof(locationName), MaxLocationNameLength),
            NormalizeStartingLocation(startingLocation),
            NormalizeOptional(routeGeoJson, nameof(routeGeoJson), MaxRouteGeoJsonLength),
            showLocationBeforeJoin ?? defaultShowBeforeJoin,
            showRouteBeforeJoin ?? defaultShowBeforeJoin,
            showMediaBeforeJoin ?? defaultShowBeforeJoin,
            startsAtUtc,
            endsAtUtc,
            capacity,
            createdAtUtc,
            participantCount: 0,
            isCancelled: false,
            recapSummary: null,
            recapDistanceKilometers: null,
            recapDurationMinutes: null,
            recapCreatedAtUtc: null,
            recapCreatedByUserId: null,
            recapUpdatedAtUtc: null);
    }

    internal static Event Rehydrate(
        Guid id,
        Guid organizerId,
        string title,
        string? description,
        EventVisibility visibility,
        Guid? groupId,
        string? locationName,
        EventLocation? startingLocation,
        string? routeGeoJson,
        bool showLocationBeforeJoin,
        bool showRouteBeforeJoin,
        bool showMediaBeforeJoin,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        int? capacity,
        int participantCount,
        DateTimeOffset createdAtUtc,
        bool isCancelled,
        string? recapSummary,
        decimal? recapDistanceKilometers,
        int? recapDurationMinutes,
        DateTimeOffset? recapCreatedAtUtc,
        Guid? recapCreatedByUserId,
        DateTimeOffset? recapUpdatedAtUtc)
    {
        return new Event(
            id,
            organizerId,
            title,
            description,
            visibility,
            groupId,
            locationName,
            startingLocation,
            routeGeoJson,
            showLocationBeforeJoin,
            showRouteBeforeJoin,
            showMediaBeforeJoin,
            startsAtUtc,
            endsAtUtc,
            capacity,
            createdAtUtc,
            participantCount,
            isCancelled,
            recapSummary,
            recapDistanceKilometers,
            recapDurationMinutes,
            recapCreatedAtUtc,
            recapCreatedByUserId,
            recapUpdatedAtUtc);
    }

    private static void ValidateCapacity(int? capacity)
    {
        if (capacity is <= 0)
        {
            throw new ArgumentException("Capacity must be greater than zero when supplied.", nameof(capacity));
        }
    }

    private static void ValidateSchedule(DateTimeOffset startsAtUtc, DateTimeOffset endsAtUtc)
    {
        if (startsAtUtc >= endsAtUtc)
        {
            throw new ArgumentException("Event start time must be before end time.", nameof(startsAtUtc));
        }
    }

    private static void ValidateVisibility(EventVisibility visibility, Guid? groupId)
    {
        if (!Enum.IsDefined(visibility))
        {
            throw new ArgumentException("Event visibility is invalid.", nameof(visibility));
        }

        if (visibility is EventVisibility.Group && groupId is null)
        {
            throw new ArgumentException("Group events require a group id.", nameof(groupId));
        }

        if (visibility is EventVisibility.Public && groupId is not null)
        {
            throw new ArgumentException("Public events cannot have a group id.", nameof(groupId));
        }

        if (visibility is EventVisibility.Private && groupId is not null)
        {
            throw new ArgumentException("Private user events cannot have a group id.", nameof(groupId));
        }
    }

    private static void ValidateRoute(EventLocation? startingLocation, string? routeGeoJson)
    {
        if (startingLocation is not null)
        {
            if ((startingLocation.Latitude is null) != (startingLocation.Longitude is null))
            {
                throw new ArgumentException("Starting latitude and longitude must be supplied together.", nameof(startingLocation));
            }

            if (startingLocation.Latitude is < -90 or > 90)
            {
                throw new ArgumentException("Starting latitude must be between -90 and 90.", nameof(startingLocation));
            }

            if (startingLocation.Longitude is < -180 or > 180)
            {
                throw new ArgumentException("Starting longitude must be between -180 and 180.", nameof(startingLocation));
            }
        }

        if (routeGeoJson?.Length > MaxRouteGeoJsonLength)
        {
            throw new ArgumentException($"Route GeoJSON cannot exceed {MaxRouteGeoJsonLength} characters.", nameof(routeGeoJson));
        }
    }

    private static EventLocation? NormalizeStartingLocation(EventLocation? startingLocation)
    {
        if (startingLocation is null)
        {
            return null;
        }

        return new EventLocation(
            NormalizeRequired(startingLocation.Name, nameof(startingLocation.Name), MaxStartingLocationNameLength),
            startingLocation.Latitude,
            startingLocation.Longitude,
            NormalizeOptional(startingLocation.Address, nameof(startingLocation.Address), MaxStartingLocationAddressLength));
    }

    private static string NormalizeRequired(string value, string parameterName, int maxLength)
    {
        value = value.Trim();

        if (string.IsNullOrWhiteSpace(value))
        {
            throw new ArgumentException($"{parameterName} is required.", parameterName);
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return value;
    }

    private static string? NormalizeOptional(string? value, string parameterName, int maxLength)
    {
        value = value?.Trim();

        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (value.Length > maxLength)
        {
            throw new ArgumentException($"{parameterName} cannot exceed {maxLength} characters.", parameterName);
        }

        return value;
    }
}
