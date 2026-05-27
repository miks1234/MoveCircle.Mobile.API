namespace MoveCircle.Modules.Groups.Infrastructure.Persistence.Entities;

public sealed class GroupEntity
{
    public Guid Id { get; set; }

    public string Name { get; set; } = string.Empty;

    public string? Description { get; set; }

    public string Kind { get; set; } = "Community";

    public string JoinPolicy { get; set; } = string.Empty;

    public Guid CreatedByUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public DateTimeOffset? UpdatedAtUtc { get; set; }

    public string? ProfileImageBlobName { get; set; }

    public string? ProfileImageFileName { get; set; }

    public string? ProfileImageContentType { get; set; }

    public long? ProfileImageLength { get; set; }

    public DateTimeOffset? ProfileImageUpdatedAtUtc { get; set; }

    public ICollection<GroupActivityEntity> Activities { get; set; } = new List<GroupActivityEntity>();

    public ICollection<GroupMembershipEntity> Memberships { get; set; } = new List<GroupMembershipEntity>();
}
