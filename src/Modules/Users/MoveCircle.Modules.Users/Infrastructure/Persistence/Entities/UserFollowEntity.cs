namespace MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;

public sealed class UserFollowEntity
{
    public Guid FollowerUserId { get; set; }

    public Guid FollowedUserId { get; set; }

    public DateTimeOffset CreatedAtUtc { get; set; }

    public UserAccountEntity Follower { get; set; } = null!;

    public UserAccountEntity Followed { get; set; } = null!;
}
