using MoveCircle.Modules.Groups.Domain;

namespace MoveCircle.Modules.Groups.Application;

public static class GroupMappings
{
    public static GroupResponse ToResponse(this Group group)
    {
        return new GroupResponse(
            group.Id,
            group.Name,
            group.Description,
            group.Kind,
            group.JoinPolicy,
            group.Activities,
            group.CreatedByUserId,
            group.CreatedAtUtc,
            group.UpdatedAtUtc,
            group.ActiveMemberCount,
            group.PendingMemberCount);
    }

    public static GroupMemberResponse ToResponse(this GroupMember member)
    {
        return new GroupMemberResponse(
            member.GroupId,
            member.UserId,
            member.Role,
            member.Status,
            member.RequestedAtUtc,
            member.JoinedAtUtc,
            member.RespondedAtUtc,
            member.RespondedByUserId);
    }
}
