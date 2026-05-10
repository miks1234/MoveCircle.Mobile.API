namespace MoveCircle.Modules.Users.Application;

public interface IUserAccountService
{
    Task<SignUpResponse> SignUpAsync(SignUpRequest request, CancellationToken cancellationToken);

    Task<UserProfileResponse> SetPasswordAsync(SetPasswordRequest request, CancellationToken cancellationToken);

    Task<SignInResponse> SignInAsync(SignInRequest request, CancellationToken cancellationToken);

    Task<TokenResponse> RequestPasswordResetAsync(
        RequestPasswordResetRequest request,
        CancellationToken cancellationToken);

    Task<UserProfileResponse> ConfirmPasswordResetAsync(
        ConfirmPasswordResetRequest request,
        CancellationToken cancellationToken);

    Task<TokenResponse> RequestEmailConfirmationAsync(
        RequestEmailConfirmationRequest request,
        CancellationToken cancellationToken);

    Task<UserProfileResponse> ConfirmEmailAsync(
        ConfirmEmailRequest request,
        CancellationToken cancellationToken);
}
