namespace MoveCircle.Modules.Groups.Application;

public interface IGroupMembershipReader
{
    Task<bool> IsActiveMemberAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);

    Task<bool> IsAdminAsync(Guid groupId, Guid userId, CancellationToken cancellationToken);
}
