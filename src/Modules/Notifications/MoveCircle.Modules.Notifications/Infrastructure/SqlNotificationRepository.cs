using System.Data;
using System.Data.Common;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Notifications.Application;
using MoveCircle.Modules.Notifications.Domain;

namespace MoveCircle.Modules.Notifications.Infrastructure;

internal sealed class SqlNotificationRepository : INotificationRepository
{
    private readonly ISqlConnectionFactory connectionFactory;

    public SqlNotificationRepository(ISqlConnectionFactory connectionFactory)
    {
        this.connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<Notification>> ListAsync(
        Guid recipientId,
        bool unreadOnly,
        CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT Id, RecipientId, Type, Title, Body, DeepLink, CreatedAtUtc, ReadAtUtc
            FROM notifications.Notifications
            WHERE RecipientId = @RecipientId
                AND (@UnreadOnly = 0 OR ReadAtUtc IS NULL)
            ORDER BY CreatedAtUtc DESC;
            """;
        command.AddParameter("@RecipientId", recipientId, DbType.Guid);
        command.AddParameter("@UnreadOnly", unreadOnly, DbType.Boolean);

        var notifications = new List<Notification>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            notifications.Add(ReadNotification(reader));
        }

        return notifications;
    }

    public async Task AddAsync(Notification notification, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO notifications.Notifications
                (Id, RecipientId, Type, Title, Body, DeepLink, CreatedAtUtc, ReadAtUtc)
            VALUES
                (@Id, @RecipientId, @Type, @Title, @Body, @DeepLink, @CreatedAtUtc, @ReadAtUtc);
            """;
        command.AddParameter("@Id", notification.Id, DbType.Guid);
        command.AddParameter("@RecipientId", notification.RecipientId, DbType.Guid);
        command.AddParameter("@Type", notification.Type, DbType.String);
        command.AddParameter("@Title", notification.Title, DbType.String);
        command.AddParameter("@Body", notification.Body, DbType.String);
        command.AddParameter("@DeepLink", notification.DeepLink, DbType.String);
        command.AddParameter("@CreatedAtUtc", notification.CreatedAtUtc, DbType.DateTimeOffset);
        command.AddParameter("@ReadAtUtc", notification.ReadAtUtc, DbType.DateTimeOffset);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<bool> MarkReadAsync(
        Guid id,
        DateTimeOffset readAtUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            UPDATE notifications.Notifications
            SET ReadAtUtc = COALESCE(ReadAtUtc, @ReadAtUtc)
            WHERE Id = @Id;
            """;
        command.AddParameter("@Id", id, DbType.Guid);
        command.AddParameter("@ReadAtUtc", readAtUtc, DbType.DateTimeOffset);

        return await command.ExecuteNonQueryAsync(cancellationToken) > 0;
    }

    private static Notification ReadNotification(DbDataReader reader)
    {
        return Notification.Rehydrate(
            reader.GetGuid("Id"),
            reader.GetGuid("RecipientId"),
            reader.GetString("Type"),
            reader.GetString("Title"),
            reader.GetString("Body"),
            reader.IsDBNull("DeepLink") ? null : reader.GetString("DeepLink"),
            reader.GetDateTimeOffset("CreatedAtUtc"),
            reader.IsDBNull("ReadAtUtc") ? null : reader.GetDateTimeOffset("ReadAtUtc"));
    }
}
