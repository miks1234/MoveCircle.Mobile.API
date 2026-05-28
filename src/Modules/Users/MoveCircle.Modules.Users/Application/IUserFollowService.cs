namespace MoveCircle.Modules.Users.Application;

public interface IUserFollowService
{
    Task<UserFollowActionResponse> FollowAsync(
        Guid followerUserId,
        Guid followedUserId,
        CancellationToken cancellationToken);

    Task<UserFollowActionResponse> UnfollowAsync(
        Guid followerUserId,
        Guid followedUserId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<UserFollowListItemResponse>?> ListFollowersAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<IReadOnlyCollection<UserFollowListItemResponse>?> ListFollowingAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<UserRelationshipSummaryResponse?> GetSummaryAsync(
        Guid currentUserId,
        Guid userId,
        CancellationToken cancellationToken);
}
