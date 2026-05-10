using MoveCircle.Modules.Users.Application;

namespace MoveCircle.Modules.Users.Infrastructure;

internal sealed class NoOpUserEmailSender : IUserEmailSender
{
    public Task SendSetPasswordEmailAsync(
        string email,
        string setPasswordUrl,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task SendPasswordResetEmailAsync(
        string email,
        string passwordResetUrl,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }

    public Task SendEmailConfirmationAsync(
        string email,
        string emailConfirmationUrl,
        CancellationToken cancellationToken)
    {
        return Task.CompletedTask;
    }
}
