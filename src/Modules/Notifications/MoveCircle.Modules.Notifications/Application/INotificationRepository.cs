using MoveCircle.Modules.Notifications.Domain;

namespace MoveCircle.Modules.Notifications.Application;

public interface INotificationRepository
{
    Task<IReadOnlyCollection<Notification>> ListAsync(
        Guid recipientId,
        bool unreadOnly,
        CancellationToken cancellationToken);

    Task AddAsync(
        Notification notification,
        IReadOnlyCollection<NotificationChannel> channels,
        CancellationToken cancellationToken);

    Task<bool> MarkReadAsync(Guid id, DateTimeOffset readAtUtc, CancellationToken cancellationToken);

    Task<PushDeviceRegistrationResponse> RegisterPushDeviceAsync(
        Guid userId,
        string deviceToken,
        string platform,
        DateTimeOffset registeredAtUtc,
        CancellationToken cancellationToken);
}
