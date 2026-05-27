using MoveCircle.Modules.Groups.Domain;

namespace MoveCircle.Modules.Groups.Application;

public sealed record CreateGroupRequest(
    string Name,
    string? Description,
    GroupKind? Kind,
    IReadOnlyCollection<GroupActivity>? Activities,
    GroupJoinPolicy JoinPolicy);
