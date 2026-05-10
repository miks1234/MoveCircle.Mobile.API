namespace MoveCircle.Modules.Groups.Domain;

public sealed record GroupMember(
    Guid GroupId,
    Guid UserId,
    GroupMemberRole Role,
    GroupMembershipStatus Status,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? JoinedAtUtc,
    DateTimeOffset? RespondedAtUtc,
    Guid? RespondedByUserId);
