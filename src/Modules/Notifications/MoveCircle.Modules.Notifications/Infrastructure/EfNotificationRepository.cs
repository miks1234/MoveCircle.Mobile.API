using Microsoft.EntityFrameworkCore;
using System.Security.Cryptography;
using System.Text;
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

    public async Task AddAsync(
        Notification notification,
        IReadOnlyCollection<NotificationChannel> channels,
        CancellationToken cancellationToken)
    {
        var entity = ToEntity(notification);
        var normalizedChannels = channels.Count == 0
            ? [NotificationChannel.InApp]
            : channels.Distinct().ToArray();

        foreach (var channel in normalizedChannels)
        {
            if (channel is NotificationChannel.Push)
            {
                var devices = await dbContext.PushDeviceRegistrations
                    .AsNoTracking()
                    .Where(device => device.UserId == notification.RecipientId && !device.IsRevoked)
                    .ToListAsync(cancellationToken);

                foreach (var device in devices)
                {
                    entity.Deliveries.Add(ToDelivery(notification.Id, channel, device.DeviceToken, notification.CreatedAtUtc));
                }

                if (devices.Count == 0)
                {
                    entity.Deliveries.Add(ToDelivery(notification.Id, channel, null, notification.CreatedAtUtc));
                }

                continue;
            }

            entity.Deliveries.Add(ToDelivery(notification.Id, channel, null, notification.CreatedAtUtc));
        }

        dbContext.Notifications.Add(entity);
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

    public async Task<PushDeviceRegistrationResponse> RegisterPushDeviceAsync(
        Guid userId,
        string deviceToken,
        string platform,
        DateTimeOffset registeredAtUtc,
        CancellationToken cancellationToken)
    {
        var tokenHash = Hash(deviceToken);
        platform = platform.Trim();

        var registration = await dbContext.PushDeviceRegistrations.SingleOrDefaultAsync(
            candidate => candidate.DeviceTokenHash == tokenHash,
            cancellationToken);

        if (registration is null)
        {
            registration = new PushDeviceRegistrationEntity
            {
                Id = Guid.CreateVersion7(),
                UserId = userId,
                DeviceTokenHash = tokenHash,
                DeviceToken = deviceToken,
                Platform = platform,
                RegisteredAtUtc = registeredAtUtc,
                LastSeenAtUtc = registeredAtUtc,
                IsRevoked = false
            };
            dbContext.PushDeviceRegistrations.Add(registration);
        }
        else
        {
            registration.UserId = userId;
            registration.DeviceToken = deviceToken;
            registration.Platform = platform;
            registration.LastSeenAtUtc = registeredAtUtc;
            registration.IsRevoked = false;
        }

        await dbContext.SaveChangesAsync(cancellationToken);

        return new PushDeviceRegistrationResponse(
            registration.Id,
            registration.UserId,
            registration.Platform,
            registration.RegisteredAtUtc,
            registration.LastSeenAtUtc);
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

    private static NotificationDeliveryEntity ToDelivery(
        Guid notificationId,
        NotificationChannel channel,
        string? destination,
        DateTimeOffset createdAtUtc)
    {
        return new NotificationDeliveryEntity
        {
            Id = Guid.CreateVersion7(),
            NotificationId = notificationId,
            Channel = channel.ToString(),
            Destination = destination,
            Status = "Queued",
            CreatedAtUtc = createdAtUtc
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

    private static string Hash(string value)
    {
        return Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(value)));
    }
}
