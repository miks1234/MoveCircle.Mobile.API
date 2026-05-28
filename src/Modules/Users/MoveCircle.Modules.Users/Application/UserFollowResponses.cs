namespace MoveCircle.Modules.Users.Application;

public enum UserFollowActionStatus
{
    Followed,
    AlreadyFollowing,
    Unfollowed,
    NotFollowing,
    NotFound,
    CannotFollowSelf
}

public sealed record UserFollowActionResponse(
    UserFollowActionStatus Status,
    Guid FollowerUserId,
    Guid FollowedUserId,
    DateTimeOffset? CreatedAtUtc);

public sealed record UserFollowListItemResponse(
    Guid UserId,
    string? DisplayName,
    string? ProfileImageUrl,
    DateTimeOffset CreatedAtUtc);

public sealed record UserRelationshipSummaryResponse(
    Guid UserId,
    int FollowersCount,
    int FollowingCount,
    bool IsFollowedByCurrentUser,
    bool IsFollowingCurrentUser);
