namespace MoveCircle.SharedKernel.Groups;

public interface IGroupMembershipReader
{
    Task<bool> IsActiveMemberAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);

    Task<bool> IsAdminAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);
}
