using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Groups.Application;
using MoveCircle.Modules.Groups.Domain;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;
using MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Groups.Infrastructure;

internal sealed class EfGroupRepository : IGroupRepository
{
    private readonly GroupsDbContext dbContext;

    public EfGroupRepository(GroupsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<Group>> ListAsync(
        GroupActivity? activity,
        CancellationToken cancellationToken)
    {
        var query = GroupsWithDetails();

        if (activity is not null)
        {
            var activityName = activity.Value.ToString();
            query = query.Where(group => group.Activities.Any(candidate => candidate.Activity == activityName));
        }

        var groups = await query
            .OrderBy(group => group.Name)
            .ToListAsync(cancellationToken);

        return groups.Select(ToDomain).ToArray();
    }

    public async Task<IReadOnlyCollection<Group>> ListForUserAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var active = GroupMembershipStatus.Active.ToString();
        var groups = await GroupsWithDetails()
            .Where(group => group.Memberships.Any(membership => membership.UserId == userId && membership.Status == active))
            .OrderBy(group => group.Name)
            .ToListAsync(cancellationToken);

        return groups.Select(ToDomain).ToArray();
    }

    public async Task<Group?> GetByIdAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        var group = await GroupsWithDetails()
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        return group is null ? null : ToDomain(group);
    }

    public Task<bool> ExistsAsync(
        Guid id,
        CancellationToken cancellationToken)
    {
        return dbContext.Groups.AnyAsync(group => group.Id == id, cancellationToken);
    }

    public async Task AddAsync(
        Group group,
        CancellationToken cancellationToken)
    {
        dbContext.Groups.Add(ToEntity(group));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<GroupJoinRequestResult> RequestToJoinAsync(
        Guid groupId,
        Guid userId,
        DateTimeOffset requestedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var group = await dbContext.Groups
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(candidate => candidate.Id == groupId, cancellationToken);

        if (group is null)
        {
            return GroupJoinRequestResult.NotFound;
        }

        var active = GroupMembershipStatus.Active.ToString();
        var pending = GroupMembershipStatus.Pending.ToString();
        var existingMembership = group.Memberships.SingleOrDefault(candidate => candidate.UserId == userId);

        if (existingMembership?.Status == active)
        {
            return GroupJoinRequestResult.AlreadyActiveMember;
        }

        if (existingMembership?.Status == pending)
        {
            return GroupJoinRequestResult.AlreadyPendingApproval;
        }

        var joinPolicy = Enum.Parse<GroupJoinPolicy>(group.JoinPolicy);
        if (joinPolicy is GroupJoinPolicy.InviteOnly)
        {
            return GroupJoinRequestResult.InviteOnly;
        }

        var status = joinPolicy is GroupJoinPolicy.Open
            ? GroupMembershipStatus.Active
            : GroupMembershipStatus.Pending;

        if (existingMembership is null)
        {
            group.Memberships.Add(new GroupMembershipEntity
            {
                GroupId = groupId,
                UserId = userId,
                Role = GroupMemberRole.Member.ToString(),
                Status = status.ToString(),
                RequestedAtUtc = requestedAtUtc,
                JoinedAtUtc = status is GroupMembershipStatus.Active ? requestedAtUtc : null
            });
        }
        else
        {
            existingMembership.Role = GroupMemberRole.Member.ToString();
            existingMembership.Status = status.ToString();
            existingMembership.RequestedAtUtc = requestedAtUtc;
            existingMembership.JoinedAtUtc = status is GroupMembershipStatus.Active ? requestedAtUtc : null;
            existingMembership.RespondedAtUtc = null;
            existingMembership.RespondedByUserId = null;
        }

        group.UpdatedAtUtc = requestedAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return status is GroupMembershipStatus.Active
            ? GroupJoinRequestResult.Joined
            : GroupJoinRequestResult.PendingApproval;
    }

    public async Task<GroupLeaveResult> LeaveAsync(
        Guid groupId,
        Guid userId,
        DateTimeOffset leftAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var group = await dbContext.Groups
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(candidate => candidate.Id == groupId, cancellationToken);

        if (group is null)
        {
            return GroupLeaveResult.NotFound;
        }

        var active = GroupMembershipStatus.Active.ToString();
        var pending = GroupMembershipStatus.Pending.ToString();
        var admin = GroupMemberRole.Admin.ToString();
        var membership = group.Memberships.SingleOrDefault(candidate => candidate.UserId == userId);

        if (membership is null ||
            membership.Status != active && membership.Status != pending)
        {
            return GroupLeaveResult.NotMember;
        }

        if (membership.Status == active &&
            membership.Role == admin &&
            !group.Memberships.Any(candidate =>
                candidate.UserId != userId &&
                candidate.Status == active &&
                candidate.Role == admin))
        {
            return GroupLeaveResult.LastAdmin;
        }

        var wasPending = membership.Status == pending;
        membership.Status = GroupMembershipStatus.Removed.ToString();
        membership.Role = GroupMemberRole.Member.ToString();
        membership.RespondedAtUtc = leftAtUtc;
        membership.RespondedByUserId = userId;
        group.UpdatedAtUtc = leftAtUtc;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return wasPending
            ? GroupLeaveResult.PendingRequestCancelled
            : GroupLeaveResult.Left;
    }

    public async Task<IReadOnlyCollection<GroupMember>> ListMembersAsync(
        Guid groupId,
        CancellationToken cancellationToken)
    {
        var active = GroupMembershipStatus.Active.ToString();

        var members = await dbContext.GroupMemberships
            .AsNoTracking()
            .Where(membership => membership.GroupId == groupId && membership.Status == active)
            .OrderByDescending(membership => membership.Role)
            .ThenBy(membership => membership.JoinedAtUtc)
            .ToListAsync(cancellationToken);

        return members.Select(ToDomain).ToArray();
    }

    public async Task<IReadOnlyCollection<GroupMember>> ListPendingJoinRequestsAsync(
        Guid groupId,
        CancellationToken cancellationToken)
    {
        var pending = GroupMembershipStatus.Pending.ToString();

        var members = await dbContext.GroupMemberships
            .AsNoTracking()
            .Where(membership => membership.GroupId == groupId && membership.Status == pending)
            .OrderBy(membership => membership.RequestedAtUtc)
            .ToListAsync(cancellationToken);

        return members.Select(ToDomain).ToArray();
    }

    public Task<GroupMembershipDecisionResult> ApproveJoinRequestAsync(
        Guid groupId,
        Guid userId,
        Guid adminUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken)
    {
        return RespondToJoinRequestAsync(
            groupId,
            userId,
            adminUserId,
            GroupMembershipStatus.Active,
            respondedAtUtc,
            cancellationToken);
    }

    public Task<GroupMembershipDecisionResult> RejectJoinRequestAsync(
        Guid groupId,
        Guid userId,
        Guid adminUserId,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken)
    {
        return RespondToJoinRequestAsync(
            groupId,
            userId,
            adminUserId,
            GroupMembershipStatus.Rejected,
            respondedAtUtc,
            cancellationToken);
    }

    public async Task<GroupAdminActionResult> AddAdminAsync(
        Guid groupId,
        Guid userId,
        Guid adminUserId,
        DateTimeOffset promotedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var group = await dbContext.Groups
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(candidate => candidate.Id == groupId, cancellationToken);

        if (group is null)
        {
            return GroupAdminActionResult.NotFound;
        }

        if (!HasActiveAdminMembership(group, adminUserId))
        {
            return GroupAdminActionResult.Forbidden;
        }

        var active = GroupMembershipStatus.Active.ToString();
        var admin = GroupMemberRole.Admin.ToString();
        var targetMembership = group.Memberships.SingleOrDefault(
            membership => membership.UserId == userId && membership.Status == active);

        if (targetMembership is null)
        {
            return GroupAdminActionResult.MemberNotFound;
        }

        if (targetMembership.Role == admin)
        {
            return GroupAdminActionResult.AlreadyAdmin;
        }

        targetMembership.Role = admin;
        group.UpdatedAtUtc = promotedAtUtc;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return GroupAdminActionResult.Success;
    }

    private async Task<GroupMembershipDecisionResult> RespondToJoinRequestAsync(
        Guid groupId,
        Guid userId,
        Guid adminUserId,
        GroupMembershipStatus decision,
        DateTimeOffset respondedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var transaction = await dbContext.Database.BeginTransactionAsync(cancellationToken);

        var group = await dbContext.Groups
            .Include(candidate => candidate.Memberships)
            .SingleOrDefaultAsync(candidate => candidate.Id == groupId, cancellationToken);

        if (group is null)
        {
            return GroupMembershipDecisionResult.NotFound;
        }

        if (!HasActiveAdminMembership(group, adminUserId))
        {
            return GroupMembershipDecisionResult.Forbidden;
        }

        var active = GroupMembershipStatus.Active.ToString();
        var pending = GroupMembershipStatus.Pending.ToString();
        var targetMembership = group.Memberships.SingleOrDefault(membership => membership.UserId == userId);

        if (targetMembership?.Status == active)
        {
            return GroupMembershipDecisionResult.AlreadyActiveMember;
        }

        if (targetMembership?.Status != pending)
        {
            return GroupMembershipDecisionResult.RequestNotFound;
        }

        targetMembership.Status = decision.ToString();
        targetMembership.RespondedAtUtc = respondedAtUtc;
        targetMembership.RespondedByUserId = adminUserId;
        targetMembership.JoinedAtUtc = decision is GroupMembershipStatus.Active ? respondedAtUtc : null;
        group.UpdatedAtUtc = respondedAtUtc;

        await dbContext.SaveChangesAsync(cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return GroupMembershipDecisionResult.Success;
    }

    private IQueryable<GroupEntity> GroupsWithDetails()
    {
        return dbContext.Groups
            .AsNoTracking()
            .AsSplitQuery()
            .Include(group => group.Activities)
            .Include(group => group.Memberships);
    }

    private static GroupEntity ToEntity(Group group)
    {
        return new GroupEntity
        {
            Id = group.Id,
            Name = group.Name,
            Description = group.Description,
            Kind = group.Kind.ToString(),
            JoinPolicy = group.JoinPolicy.ToString(),
            CreatedByUserId = group.CreatedByUserId,
            CreatedAtUtc = group.CreatedAtUtc,
            UpdatedAtUtc = group.UpdatedAtUtc,
            Activities = group.Activities
                .Select(activity => new GroupActivityEntity
                {
                    GroupId = group.Id,
                    Activity = activity.ToString()
                })
                .ToList(),
            Memberships =
            [
                new GroupMembershipEntity
                {
                    GroupId = group.Id,
                    UserId = group.CreatedByUserId,
                    Role = GroupMemberRole.Admin.ToString(),
                    Status = GroupMembershipStatus.Active.ToString(),
                    RequestedAtUtc = group.CreatedAtUtc,
                    JoinedAtUtc = group.CreatedAtUtc
                }
            ]
        };
    }

    private static Group ToDomain(GroupEntity entity)
    {
        var active = GroupMembershipStatus.Active.ToString();
        var pending = GroupMembershipStatus.Pending.ToString();

        return Group.Rehydrate(
            entity.Id,
            entity.Name,
            entity.Description,
            Enum.Parse<GroupKind>(entity.Kind),
            Enum.Parse<GroupJoinPolicy>(entity.JoinPolicy),
            entity.Activities
                .Select(activity => Enum.Parse<GroupActivity>(activity.Activity))
                .OrderBy(activity => activity)
                .ToArray(),
            entity.CreatedByUserId,
            entity.CreatedAtUtc,
            entity.UpdatedAtUtc,
            entity.Memberships.Count(membership => membership.Status == active),
            entity.Memberships.Count(membership => membership.Status == pending));
    }

    private static GroupMember ToDomain(GroupMembershipEntity entity)
    {
        return new GroupMember(
            entity.GroupId,
            entity.UserId,
            Enum.Parse<GroupMemberRole>(entity.Role),
            Enum.Parse<GroupMembershipStatus>(entity.Status),
            entity.RequestedAtUtc,
            entity.JoinedAtUtc,
            entity.RespondedAtUtc,
            entity.RespondedByUserId);
    }

    private static bool HasActiveAdminMembership(GroupEntity group, Guid userId)
    {
        var active = GroupMembershipStatus.Active.ToString();
        var admin = GroupMemberRole.Admin.ToString();

        return group.Memberships.Any(
            membership =>
                membership.UserId == userId &&
                membership.Status == active &&
                membership.Role == admin);
    }
}
