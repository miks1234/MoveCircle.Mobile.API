namespace MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

public sealed class GroupMembershipEntity
{
    public Guid GroupId { get; set; }

    public Guid UserId { get; set; }

    public string Role { get; set; } = string.Empty;

    public string Status { get; set; } = string.Empty;

    public DateTimeOffset RequestedAtUtc { get; set; }

    public DateTimeOffset? JoinedAtUtc { get; set; }

    public DateTimeOffset? RespondedAtUtc { get; set; }

    public Guid? RespondedByUserId { get; set; }

    public GroupEntity Group { get; set; } = null!;
}
