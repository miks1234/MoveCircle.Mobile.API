namespace MoveCircle.Modules.Users.Application;

public sealed record UpdateUserProfileRequest(
    string? DisplayName,
    string? Bio,
    string? BroadLocation,
    IReadOnlyCollection<string>? PreferredActivities,
    string? Pace,
    string? SkillLevel,
    UserProfileVisibilityRequest? Visibility);

public sealed record UserProfileVisibilityRequest(
    bool? ShowBio,
    bool? ShowBroadLocation,
    bool? ShowPreferredActivities,
    bool? ShowPace,
    bool? ShowSkillLevel);
