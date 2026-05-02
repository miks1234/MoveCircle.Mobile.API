using MoveCircle.Modules.Notifications.Domain;

namespace MoveCircle.Modules.Notifications.Application;

public interface INotificationRepository
{
    Task<IReadOnlyCollection<Notification>> ListAsync(
        Guid recipientId,
        bool unreadOnly,
        CancellationToken cancellationToken);

    Task AddAsync(Notification notification, CancellationToken cancellationToken);

    Task<bool> MarkReadAsync(Guid id, DateTimeOffset readAtUtc, CancellationToken cancellationToken);
}
