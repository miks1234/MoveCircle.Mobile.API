using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Groups.Application;
using MoveCircle.Modules.Groups.Domain;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;

namespace MoveCircle.Modules.Groups.Infrastructure;

internal sealed class GroupMembershipReader : IGroupMembershipReader
{
    private readonly GroupsDbContext dbContext;

    public GroupMembershipReader(GroupsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public Task<bool> IsActiveMemberAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var active = GroupMembershipStatus.Active.ToString();

        return dbContext.GroupMemberships.AnyAsync(
            membership =>
                membership.GroupId == groupId &&
                membership.UserId == userId &&
                membership.Status == active,
            cancellationToken);
    }

    public Task<bool> IsAdminAsync(
        Guid groupId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var active = GroupMembershipStatus.Active.ToString();
        var admin = GroupMemberRole.Admin.ToString();

        return dbContext.GroupMemberships.AnyAsync(
            membership =>
                membership.GroupId == groupId &&
                membership.UserId == userId &&
                membership.Status == active &&
                membership.Role == admin,
            cancellationToken);
    }
}
