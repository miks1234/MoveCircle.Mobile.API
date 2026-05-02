using MoveCircle.SharedKernel.Domain;

namespace MoveCircle.Modules.Events.Domain;

public sealed class Event : Entity<Guid>
{
    private const int MaxDescriptionLength = 2_000;
    private const int MaxLocationNameLength = 160;
    private const int MaxTitleLength = 120;

    private Event(
        Guid id,
        Guid organizerId,
        string title,
        string? description,
        EventVisibility visibility,
        Guid? groupId,
        string? locationName,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        int? capacity,
        DateTimeOffset createdAtUtc,
        int participantCount,
        bool isCancelled)
        : base(id)
    {
        OrganizerId = organizerId;
        Title = title;
        Description = description;
        Visibility = visibility;
        GroupId = groupId;
        LocationName = locationName;
        StartsAtUtc = startsAtUtc;
        EndsAtUtc = endsAtUtc;
        Capacity = capacity;
        CreatedAtUtc = createdAtUtc;
        ParticipantCount = participantCount;
        IsCancelled = isCancelled;
    }

    public Guid OrganizerId { get; }

    public string Title { get; }

    public string? Description { get; }

    public EventVisibility Visibility { get; }

    public Guid? GroupId { get; }

    public string? LocationName { get; }

    public DateTimeOffset StartsAtUtc { get; }

    public DateTimeOffset EndsAtUtc { get; }

    public int? Capacity { get; }

    public int ParticipantCount { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public bool IsCancelled { get; }

    public static Event Create(
        Guid organizerId,
        string title,
        string? description,
        EventVisibility visibility,
        Guid? groupId,
        string? locationName,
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

        return new Event(
            Guid.CreateVersion7(),
            organizerId,
            NormalizeRequired(title, nameof(title), MaxTitleLength),
            NormalizeOptional(description, nameof(description), MaxDescriptionLength),
            visibility,
            groupId,
            NormalizeOptional(locationName, nameof(locationName), MaxLocationNameLength),
            startsAtUtc,
            endsAtUtc,
            capacity,
            createdAtUtc,
            participantCount: 0,
            isCancelled: false);
    }

    internal static Event Rehydrate(
        Guid id,
        Guid organizerId,
        string title,
        string? description,
        EventVisibility visibility,
        Guid? groupId,
        string? locationName,
        DateTimeOffset startsAtUtc,
        DateTimeOffset endsAtUtc,
        int? capacity,
        int participantCount,
        DateTimeOffset createdAtUtc,
        bool isCancelled)
    {
        return new Event(
            id,
            organizerId,
            title,
            description,
            visibility,
            groupId,
            locationName,
            startsAtUtc,
            endsAtUtc,
            capacity,
            createdAtUtc,
            participantCount,
            isCancelled);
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
