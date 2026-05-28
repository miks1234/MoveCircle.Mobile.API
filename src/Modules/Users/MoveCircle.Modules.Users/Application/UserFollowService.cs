using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Time;
using MoveCircle.SharedKernel.Users;

namespace MoveCircle.Modules.Users.Application;

internal sealed class UserFollowService : IUserFollowService, IUserFollowReader
{
    private readonly UsersDbContext dbContext;
    private readonly ISystemClock clock;

    public UserFollowService(
        UsersDbContext dbContext,
        ISystemClock clock)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    public async Task<UserFollowActionResponse> FollowAsync(
        Guid followerUserId,
        Guid followedUserId,
        CancellationToken cancellationToken)
    {
        if (followerUserId == followedUserId)
        {
            return new UserFollowActionResponse(
                UserFollowActionStatus.CannotFollowSelf,
                followerUserId,
                followedUserId,
                CreatedAtUtc: null);
        }

        var followedExists = await dbContext.Users.AnyAsync(
            user => user.Id == followedUserId,
            cancellationToken);

        if (!followedExists)
        {
            return new UserFollowActionResponse(
                UserFollowActionStatus.NotFound,
                followerUserId,
                followedUserId,
                CreatedAtUtc: null);
        }

        var existing = await dbContext.UserFollows
            .AsNoTracking()
            .SingleOrDefaultAsync(
                follow =>
                    follow.FollowerUserId == followerUserId &&
                    follow.FollowedUserId == followedUserId,
                cancellationToken);

        if (existing is not null)
        {
            return new UserFollowActionResponse(
                UserFollowActionStatus.AlreadyFollowing,
                existing.FollowerUserId,
                existing.FollowedUserId,
                existing.CreatedAtUtc);
        }

        var now = clock.UtcNow;
        dbContext.UserFollows.Add(new UserFollowEntity
        {
            FollowerUserId = followerUserId,
            FollowedUserId = followedUserId,
            CreatedAtUtc = now
        });

        await dbContext.SaveChangesAsync(cancellationToken);

        return new UserFollowActionResponse(
            UserFollowActionStatus.Followed,
            followerUserId,
            followedUserId,
            now);
    }

    public async Task<UserFollowActionResponse> UnfollowAsync(
        Guid followerUserId,
        Guid followedUserId,
        CancellationToken cancellationToken)
    {
        if (followerUserId == followedUserId)
        {
            return new UserFollowActionResponse(
                UserFollowActionStatus.CannotFollowSelf,
                followerUserId,
                followedUserId,
                CreatedAtUtc: null);
        }

        var followedExists = await dbContext.Users.AnyAsync(
            user => user.Id == followedUserId,
            cancellationToken);

        if (!followedExists)
        {
            return new UserFollowActionResponse(
                UserFollowActionStatus.NotFound,
                followerUserId,
                followedUserId,
                CreatedAtUtc: null);
        }

        var existing = await dbContext.UserFollows.SingleOrDefaultAsync(
            follow =>
                follow.FollowerUserId == followerUserId &&
                follow.FollowedUserId == followedUserId,
            cancellationToken);

        if (existing is null)
        {
            return new UserFollowActionResponse(
                UserFollowActionStatus.NotFollowing,
                followerUserId,
                followedUserId,
                CreatedAtUtc: null);
        }

        var followedAtUtc = existing.CreatedAtUtc;
        dbContext.UserFollows.Remove(existing);
        await dbContext.SaveChangesAsync(cancellationToken);

        return new UserFollowActionResponse(
            UserFollowActionStatus.Unfollowed,
            followerUserId,
            followedUserId,
            followedAtUtc);
    }

    public async Task<IReadOnlyCollection<UserFollowListItemResponse>?> ListFollowersAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var exists = await UserExistsAsync(userId, cancellationToken);
        if (!exists)
        {
            return null;
        }

        return await dbContext.UserFollows
            .AsNoTracking()
            .Where(follow => follow.FollowedUserId == userId)
            .OrderByDescending(follow => follow.CreatedAtUtc)
            .Select(follow => new UserFollowListItemResponse(
                follow.FollowerUserId,
                follow.Follower.DisplayName,
                BuildProfileImageUrl(follow.FollowerUserId, follow.Follower.ProfileImageBlobName),
                follow.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<UserFollowListItemResponse>?> ListFollowingAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        var exists = await UserExistsAsync(userId, cancellationToken);
        if (!exists)
        {
            return null;
        }

        return await dbContext.UserFollows
            .AsNoTracking()
            .Where(follow => follow.FollowerUserId == userId)
            .OrderByDescending(follow => follow.CreatedAtUtc)
            .Select(follow => new UserFollowListItemResponse(
                follow.FollowedUserId,
                follow.Followed.DisplayName,
                BuildProfileImageUrl(follow.FollowedUserId, follow.Followed.ProfileImageBlobName),
                follow.CreatedAtUtc))
            .ToListAsync(cancellationToken);
    }

    public async Task<UserRelationshipSummaryResponse?> GetSummaryAsync(
        Guid currentUserId,
        Guid userId,
        CancellationToken cancellationToken)
    {
        var exists = await UserExistsAsync(userId, cancellationToken);
        if (!exists)
        {
            return null;
        }

        var followersCount = await dbContext.UserFollows.CountAsync(
            follow => follow.FollowedUserId == userId,
            cancellationToken);
        var followingCount = await dbContext.UserFollows.CountAsync(
            follow => follow.FollowerUserId == userId,
            cancellationToken);
        var isFollowedByCurrentUser = await IsFollowingAsync(currentUserId, userId, cancellationToken);
        var isFollowingCurrentUser = await IsFollowingAsync(userId, currentUserId, cancellationToken);

        return new UserRelationshipSummaryResponse(
            userId,
            followersCount,
            followingCount,
            isFollowedByCurrentUser,
            isFollowingCurrentUser);
    }

    public async Task<IReadOnlyCollection<Guid>> GetFollowingIdsAsync(
        Guid userId,
        CancellationToken cancellationToken)
    {
        return await dbContext.UserFollows
            .AsNoTracking()
            .Where(follow => follow.FollowerUserId == userId)
            .Select(follow => follow.FollowedUserId)
            .ToListAsync(cancellationToken);
    }

    public async Task<bool> IsFollowingAsync(
        Guid followerUserId,
        Guid followedUserId,
        CancellationToken cancellationToken)
    {
        return await dbContext.UserFollows.AnyAsync(
            follow =>
                follow.FollowerUserId == followerUserId &&
                follow.FollowedUserId == followedUserId,
            cancellationToken);
    }

    private Task<bool> UserExistsAsync(Guid userId, CancellationToken cancellationToken)
    {
        return dbContext.Users.AnyAsync(user => user.Id == userId, cancellationToken);
    }

    private static string? BuildProfileImageUrl(Guid userId, string? blobName)
    {
        return string.IsNullOrWhiteSpace(blobName)
            ? null
            : $"/api/v1/users/{userId}/profile-image";
    }
}
