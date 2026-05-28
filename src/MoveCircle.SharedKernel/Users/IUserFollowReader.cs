namespace MoveCircle.SharedKernel.Users;

public interface IUserFollowReader
{
    Task<IReadOnlyCollection<Guid>> GetFollowingIdsAsync(
        Guid userId,
        CancellationToken cancellationToken);

    Task<bool> IsFollowingAsync(
        Guid followerUserId,
        Guid followedUserId,
        CancellationToken cancellationToken);
}
