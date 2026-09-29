namespace MoveCircle.Modules.Users.Application;

public sealed record UserProfileDetailsResponse(
    Guid UserId,
    string? DisplayName,
    string? Bio,
    string? BroadLocation,
    IReadOnlyCollection<string>? PreferredActivities,
    string? Pace,
    string? SkillLevel,
    string? ProfileImageUrl,
    UserProfileVisibilityResponse Visibility,
    UserProfileStatsResponse Stats,
    bool IsFollowedByCurrentUser,
    bool IsFollowingCurrentUser);

public sealed record UserProfileVisibilityResponse(
    bool ShowBio,
    bool ShowBroadLocation,
    bool ShowPreferredActivities,
    bool ShowPace,
    bool ShowSkillLevel);

public sealed record UserProfileStatsResponse(
    int FollowersCount,
    int FollowingCount);
