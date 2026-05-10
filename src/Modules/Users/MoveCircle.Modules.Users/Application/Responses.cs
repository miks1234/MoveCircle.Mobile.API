namespace MoveCircle.Modules.Users.Application;

public sealed record SignUpResponse(
    Guid UserId,
    string Email,
    string? DisplayName,
    bool EmailConfirmed,
    string SetPasswordToken,
    string SetPasswordUrl,
    DateTimeOffset ExpiresAtUtc);

public sealed record UserProfileResponse(
    Guid UserId,
    string Email,
    string? DisplayName,
    bool EmailConfirmed);

public sealed record SignInResponse(
    Guid UserId,
    string Email,
    string? DisplayName,
    bool EmailConfirmed,
    string SessionToken,
    DateTimeOffset ExpiresAtUtc);

public sealed record TokenResponse(
    string Email,
    string? Token,
    string? Url,
    DateTimeOffset? ExpiresAtUtc,
    string Message);
