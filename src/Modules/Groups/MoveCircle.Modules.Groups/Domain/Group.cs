using MoveCircle.SharedKernel.Domain;

namespace MoveCircle.Modules.Groups.Domain;

public sealed class Group : Entity<Guid>
{
    private const int MaxDescriptionLength = 1_000;
    private const int MaxNameLength = 120;

    private Group(
        Guid id,
        string name,
        string? description,
        GroupKind kind,
        GroupJoinPolicy joinPolicy,
        IReadOnlyCollection<GroupActivity> activities,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? updatedAtUtc,
        int activeMemberCount,
        int pendingMemberCount)
        : base(id)
    {
        Name = name;
        Description = description;
        Kind = kind;
        JoinPolicy = joinPolicy;
        Activities = activities;
        CreatedByUserId = createdByUserId;
        CreatedAtUtc = createdAtUtc;
        UpdatedAtUtc = updatedAtUtc;
        ActiveMemberCount = activeMemberCount;
        PendingMemberCount = pendingMemberCount;
    }

    public string Name { get; }

    public string? Description { get; }

    public GroupKind Kind { get; }

    public GroupJoinPolicy JoinPolicy { get; }

    public IReadOnlyCollection<GroupActivity> Activities { get; }

    public Guid CreatedByUserId { get; }

    public DateTimeOffset CreatedAtUtc { get; }

    public DateTimeOffset? UpdatedAtUtc { get; }

    public int ActiveMemberCount { get; }

    public int PendingMemberCount { get; }

    public static Group Create(
        Guid createdByUserId,
        string name,
        string? description,
        GroupKind kind,
        IEnumerable<GroupActivity>? activities,
        GroupJoinPolicy joinPolicy,
        DateTimeOffset createdAtUtc)
    {
        if (createdByUserId == Guid.Empty)
        {
            throw new ArgumentException("Creator user id is required.", nameof(createdByUserId));
        }

        if (!Enum.IsDefined(joinPolicy))
        {
            throw new ArgumentException("Group join policy is invalid.", nameof(joinPolicy));
        }

        if (!Enum.IsDefined(kind))
        {
            throw new ArgumentException("Group kind is invalid.", nameof(kind));
        }

        return new Group(
            Guid.CreateVersion7(),
            NormalizeRequired(name, nameof(name), MaxNameLength),
            NormalizeOptional(description, nameof(description), MaxDescriptionLength),
            kind,
            joinPolicy,
            NormalizeActivities(activities),
            createdByUserId,
            createdAtUtc,
            updatedAtUtc: null,
            activeMemberCount: 1,
            pendingMemberCount: 0);
    }

    internal static Group Rehydrate(
        Guid id,
        string name,
        string? description,
        GroupKind kind,
        GroupJoinPolicy joinPolicy,
        IReadOnlyCollection<GroupActivity> activities,
        Guid createdByUserId,
        DateTimeOffset createdAtUtc,
        DateTimeOffset? updatedAtUtc,
        int activeMemberCount,
        int pendingMemberCount)
    {
        return new Group(
            id,
            name,
            description,
            kind,
            joinPolicy,
            activities,
            createdByUserId,
            createdAtUtc,
            updatedAtUtc,
            activeMemberCount,
            pendingMemberCount);
    }

    private static IReadOnlyCollection<GroupActivity> NormalizeActivities(IEnumerable<GroupActivity>? activities)
    {
        var normalized = (activities ?? [])
            .Distinct()
            .OrderBy(activity => activity)
            .ToArray();

        if (normalized.Length == 0)
        {
            throw new ArgumentException("At least one group activity is required.", nameof(activities));
        }

        if (normalized.Any(activity => !Enum.IsDefined(activity)))
        {
            throw new ArgumentException("One or more group activities are invalid.", nameof(activities));
        }

        return normalized;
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
