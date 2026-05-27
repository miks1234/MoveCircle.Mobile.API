namespace MoveCircle.Modules.Users.Application;

public interface IUserSessionService
{
    Task<IReadOnlyCollection<UserSessionResponse>> ListAsync(
        Guid userId,
        Guid? currentSessionId,
        CancellationToken cancellationToken);

    Task<bool> RevokeAsync(
        Guid userId,
        Guid sessionId,
        CancellationToken cancellationToken);

    Task<int> RevokeOthersAsync(
        Guid userId,
        Guid currentSessionId,
        CancellationToken cancellationToken);
}
