namespace MoveCircle.Modules.Users.Application;

public sealed record SignUpRequest(
    string Email,
    string? DisplayName);

public sealed record SetPasswordRequest(
    string Email,
    string Token,
    string Password,
    string ConfirmPassword);

public sealed record SignInRequest(
    string Email,
    string Password);

public sealed record RequestPasswordResetRequest(string Email);

public sealed record ConfirmPasswordResetRequest(
    string Email,
    string Token,
    string Password,
    string ConfirmPassword);

public sealed record RequestEmailConfirmationRequest(string Email);

public sealed record ConfirmEmailRequest(
    string Email,
    string Token);
