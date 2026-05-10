namespace MoveCircle.Modules.Users.Application;

public interface IUserEmailSender
{
    Task SendSetPasswordEmailAsync(
        string email,
        string setPasswordUrl,
        CancellationToken cancellationToken);

    Task SendPasswordResetEmailAsync(
        string email,
        string passwordResetUrl,
        CancellationToken cancellationToken);

    Task SendEmailConfirmationAsync(
        string email,
        string emailConfirmationUrl,
        CancellationToken cancellationToken);
}
