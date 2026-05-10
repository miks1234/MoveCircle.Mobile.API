using Microsoft.EntityFrameworkCore;
using MoveCircle.Modules.Notifications.Application;
using MoveCircle.Modules.Notifications.Domain;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence.Entities;

namespace MoveCircle.Modules.Notifications.Infrastructure;

internal sealed class EfNotificationRepository : INotificationRepository
{
    private readonly NotificationsDbContext dbContext;

    public EfNotificationRepository(NotificationsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public async Task<IReadOnlyCollection<Notification>> ListAsync(
        Guid recipientId,
        bool unreadOnly,
        CancellationToken cancellationToken)
    {
        var query = dbContext.Notifications
            .AsNoTracking()
            .Where(notification => notification.RecipientId == recipientId);

        if (unreadOnly)
        {
            query = query.Where(notification => notification.ReadAtUtc == null);
        }

        var notifications = await query
            .OrderByDescending(notification => notification.CreatedAtUtc)
            .ToListAsync(cancellationToken);

        return notifications.Select(ToDomain).ToArray();
    }

    public async Task AddAsync(Notification notification, CancellationToken cancellationToken)
    {
        dbContext.Notifications.Add(ToEntity(notification));
        await dbContext.SaveChangesAsync(cancellationToken);
    }

    public async Task<bool> MarkReadAsync(
        Guid id,
        DateTimeOffset readAtUtc,
        CancellationToken cancellationToken)
    {
        var notification = await dbContext.Notifications
            .SingleOrDefaultAsync(candidate => candidate.Id == id, cancellationToken);

        if (notification is null)
        {
            return false;
        }

        notification.ReadAtUtc ??= readAtUtc;
        await dbContext.SaveChangesAsync(cancellationToken);

        return true;
    }

    private static NotificationEntity ToEntity(Notification notification)
    {
        return new NotificationEntity
        {
            Id = notification.Id,
            RecipientId = notification.RecipientId,
            Type = notification.Type,
            Title = notification.Title,
            Body = notification.Body,
            DeepLink = notification.DeepLink,
            CreatedAtUtc = notification.CreatedAtUtc,
            ReadAtUtc = notification.ReadAtUtc
        };
    }

    private static Notification ToDomain(NotificationEntity entity)
    {
        return Notification.Rehydrate(
            entity.Id,
            entity.RecipientId,
            entity.Type,
            entity.Title,
            entity.Body,
            entity.DeepLink,
            entity.CreatedAtUtc,
            entity.ReadAtUtc);
    }
}
