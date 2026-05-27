using MoveCircle.Modules.Groups.Domain;

namespace MoveCircle.Modules.Groups.Application;

public sealed record GroupResponse(
    Guid Id,
    string Name,
    string? Description,
    GroupKind Kind,
    GroupJoinPolicy JoinPolicy,
    IReadOnlyCollection<GroupActivity> Activities,
    Guid CreatedByUserId,
    DateTimeOffset CreatedAtUtc,
    DateTimeOffset? UpdatedAtUtc,
    int ActiveMemberCount,
    int PendingMemberCount);

public sealed record GroupMemberResponse(
    Guid GroupId,
    Guid UserId,
    GroupMemberRole Role,
    GroupMembershipStatus Status,
    DateTimeOffset RequestedAtUtc,
    DateTimeOffset? JoinedAtUtc,
    DateTimeOffset? RespondedAtUtc,
    Guid? RespondedByUserId);

public sealed record JoinGroupResponse(
    Guid GroupId,
    Guid UserId,
    GroupMembershipStatus Status,
    string Message);
