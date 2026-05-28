using MoveCircle.Modules.Groups.Domain;

namespace MoveCircle.Modules.Groups.Application;

public interface IGroupRepository
{
    Task<IReadOnlyCollection<Group>> ListAsync(
        GroupActivity? activity,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<Group>> ListForUserAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<Group?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken);

    Task AddAsync(
        Group group,
        CancellationToken cancellationToken);

    Task<GroupJoinRequestResult> RequestToJoinAsync(
        Guid groupId,
        Guid userId,
        DateTimeOffset requestedAtUtc,
        CancellationToken cancellationToken);

    Task<GroupLeaveResult> LeaveAsync(
        Guid groupId,
        Guid userId,
        DateTimeOffset leftAtUtc,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<GroupMember>> ListMembersAsync(
        Guid groupId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<GroupMember>> ListPendingJoinRequestsAsync(
        Guid groupId,
        CancellationToken cancellationToken);

    Task<GroupMembershipDecisionResult> ApproveJoinRequestAsync(
        Guid groupId,
        Guid userId,
        Guid adminUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken);

    Task<GroupMembershipDecisionResult> RejectJoinRequestAsync(
        Guid groupId,
        Guid userId,
        Guid adminUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken);

    Task<GroupAdminActionResult> AddAdminAsync(
        Guid groupId,
        Guid userId,
        Guid adminUserId,
        DateTimeOffset promotedAtUtc,
        CancellationToken cancellationToken);
}
