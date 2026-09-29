using System.Text.Json;
using Microsoft.AspNetCore.Http;
using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Users.Infrastructure.Persistence;
using MoveCircle.Modules.Users.Infrastructure.Persistence.Entities;
using MoveCircle.SharedKernel.Time;

namespace MoveCircle.Modules.Users.Application;

internal sealed class UserProfileDetailsService : IUserProfileDetailsService
{
    private const int MaxDisplayNameLength = 80;
    private const int MaxBioLength = 500;
    private const int MaxBroadLocationLength = 120;
    private const int MaxPaceLength = 80;
    private const int MaxSkillLevelLength = 80;
    private const int MaxActivityLength = 40;
    private const int MaxActivityCount = 10;
    private const int MaxPreferredActivitiesJsonLength = 1000;

    private readonly UsersDbContext dbContext;
    private readonly ISystemClock clock;

    public UserProfileDetailsService(
        UsersDbContext dbContext,
        ISystemClock clock)
    {
        this.dbContext = dbContext;
        this.clock = clock;
    }

    public async Task<UserProfileDetailsResponse?> GetAsync(
        Guid currentUserId,
        Guid profileUserId,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users
            .AsNoTracking()
            .SingleOrDefaultAsync(candidate => candidate.Id == profileUserId, cancellationToken);

        if (user is null)
        {
            return null;
        }

        return await ToResponseAsync(user, currentUserId, cancellationToken);
    }

    public async Task<UserProfileDetailsResponse?> UpdateAsync(
        Guid userId,
        UpdateUserProfileRequest request,
        CancellationToken cancellationToken)
    {
        var user = await dbContext.Users.SingleOrDefaultAsync(
            candidate => candidate.Id == userId,
            cancellationToken);

        if (user is null)
        {
            return null;
        }

        user.DisplayName = NormalizeOptionalText(request.DisplayName, MaxDisplayNameLength, "displayName", "Display name");
        user.Bio = NormalizeOptionalText(request.Bio, MaxBioLength, "bio", "Bio");
        user.BroadLocation = NormalizeOptionalText(request.BroadLocation, MaxBroadLocationLength, "broadLocation", "Broad location");
        user.PreferredActivitiesJson = SerializePreferredActivities(request.PreferredActivities);
        user.Pace = NormalizeOptionalText(request.Pace, MaxPaceLength, "pace", "Pace");
        user.SkillLevel = NormalizeOptionalText(request.SkillLevel, MaxSkillLevelLength, "skillLevel", "Skill level");

        if (request.Visibility is not null)
        {
            user.ShowBio = request.Visibility.ShowBio ?? user.ShowBio;
            user.ShowBroadLocation = request.Visibility.ShowBroadLocation ?? user.ShowBroadLocation;
            user.ShowPreferredActivities = request.Visibility.ShowPreferredActivities ?? user.ShowPreferredActivities;
            user.ShowPace = request.Visibility.ShowPace ?? user.ShowPace;
            user.ShowSkillLevel = request.Visibility.ShowSkillLevel ?? user.ShowSkillLevel;
        }

        user.UpdatedAtUtc = clock.UtcNow;
        await dbContext.SaveChangesAsync(cancellationToken);

        return await ToResponseAsync(user, userId, cancellationToken);
    }

    private async Task<UserProfileDetailsResponse> ToResponseAsync(
        UserAccountEntity user,
        Guid currentUserId,
        CancellationToken cancellationToken)
    {
        var isOwner = user.Id == currentUserId;
        var followersCount = await dbContext.UserFollows.CountAsync(
            follow => follow.FollowedUserId == user.Id,
            cancellationToken);
        var followingCount = await dbContext.UserFollows.CountAsync(
            follow => follow.FollowerUserId == user.Id,
            cancellationToken);
        var isFollowedByCurrentUser = !isOwner && await dbContext.UserFollows.AnyAsync(
            follow => follow.FollowerUserId == currentUserId && follow.FollowedUserId == user.Id,
            cancellationToken);
        var isFollowingCurrentUser = !isOwner && await dbContext.UserFollows.AnyAsync(
            follow => follow.FollowerUserId == user.Id && follow.FollowedUserId == currentUserId,
            cancellationToken);

        return new UserProfileDetailsResponse(
            user.Id,
            user.DisplayName,
            CanShow(isOwner, user.ShowBio) ? user.Bio : null,
            CanShow(isOwner, user.ShowBroadLocation) ? user.BroadLocation : null,
            CanShow(isOwner, user.ShowPreferredActivities) ? DeserializePreferredActivities(user.PreferredActivitiesJson) : null,
            CanShow(isOwner, user.ShowPace) ? user.Pace : null,
            CanShow(isOwner, user.ShowSkillLevel) ? user.SkillLevel : null,
            BuildProfileImageUrl(user.Id, user.ProfileImageBlobName),
            new UserProfileVisibilityResponse(
                user.ShowBio,
                user.ShowBroadLocation,
                user.ShowPreferredActivities,
                user.ShowPace,
                user.ShowSkillLevel),
            new UserProfileStatsResponse(followersCount, followingCount),
            isFollowedByCurrentUser,
            isFollowingCurrentUser);
    }

    private static string? NormalizeOptionalText(
        string? value,
        int maxLength,
        string key,
        string label)
    {
        value = value?.Trim();
        if (string.IsNullOrWhiteSpace(value))
        {
            return null;
        }

        if (value.Length > maxLength)
        {
            throw new UserAccountException(
                StatusCodes.Status400BadRequest,
                key,
                $"{label} cannot exceed {maxLength} characters.");
        }

        return value;
    }

    private static string? SerializePreferredActivities(IReadOnlyCollection<string>? activities)
    {
        if (activities is null || activities.Count == 0)
        {
            return null;
        }

        var normalized = activities
            .Select(activity => NormalizeOptionalText(activity, MaxActivityLength, "preferredActivities", "Preferred activity"))
            .Where(activity => activity is not null)
            .Distinct(StringComparer.OrdinalIgnoreCase)
            .Cast<string>()
            .Take(MaxActivityCount + 1)
            .ToArray();

        if (normalized.Length > MaxActivityCount)
        {
            throw new UserAccountException(
                StatusCodes.Status400BadRequest,
                "preferredActivities",
                $"Preferred activities cannot contain more than {MaxActivityCount} values.");
        }

        if (normalized.Length == 0)
        {
            return null;
        }

        var json = JsonSerializer.Serialize(normalized);
        if (json.Length > MaxPreferredActivitiesJsonLength)
        {
            throw new UserAccountException(
                StatusCodes.Status400BadRequest,
                "preferredActivities",
                $"Preferred activities cannot exceed {MaxPreferredActivitiesJsonLength} stored characters.");
        }

        return json;
    }

    private static IReadOnlyCollection<string> DeserializePreferredActivities(string? json)
    {
        if (string.IsNullOrWhiteSpace(json))
        {
            return [];
        }

        try
        {
            return JsonSerializer.Deserialize<IReadOnlyCollection<string>>(json) ?? [];
        }
        catch (JsonException)
        {
            return [];
        }
    }

    private static bool CanShow(bool isOwner, bool isVisible)
    {
        return isOwner || isVisible;
    }

    private static string? BuildProfileImageUrl(Guid userId, string? blobName)
    {
        return string.IsNullOrWhiteSpace(blobName)
            ? null
            : $"/api/v1/users/{userId}/profile-image";
    }
}
