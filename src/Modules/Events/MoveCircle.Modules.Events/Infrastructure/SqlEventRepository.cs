using System.Data;
using System.Data.Common;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Events.Application;
using MoveCircle.Modules.Events.Domain;

namespace MoveCircle.Modules.Events.Infrastructure;

internal sealed class SqlEventRepository : IEventRepository
{
    private readonly ISqlConnectionFactory connectionFactory;

    public SqlEventRepository(ISqlConnectionFactory connectionFactory)
    {
        this.connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<Event>> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = EventSelectSql + """
            WHERE e.IsCancelled = 0
            GROUP BY e.Id, e.OrganizerId, e.Title, e.Description, e.Visibility, e.GroupId, e.LocationName,
                e.StartsAtUtc, e.EndsAtUtc, e.Capacity, e.CreatedAtUtc, e.IsCancelled
            ORDER BY e.StartsAtUtc;
            """;

        var events = new List<Event>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            events.Add(ReadEvent(reader));
        }

        return events;
    }

    public async Task<Event?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = EventSelectSql + """
            WHERE e.Id = @Id AND e.IsCancelled = 0
            GROUP BY e.Id, e.OrganizerId, e.Title, e.Description, e.Visibility, e.GroupId, e.LocationName,
                e.StartsAtUtc, e.EndsAtUtc, e.Capacity, e.CreatedAtUtc, e.IsCancelled;
            """;
        command.AddParameter("@Id", id, DbType.Guid);

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadEvent(reader) : null;
    }

    public async Task AddAsync(Event appEvent, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO events.Events
                (Id, OrganizerId, Title, Description, Visibility, GroupId, LocationName, StartsAtUtc,
                 EndsAtUtc, Capacity, CreatedAtUtc, IsCancelled)
            VALUES
                (@Id, @OrganizerId, @Title, @Description, @Visibility, @GroupId, @LocationName, @StartsAtUtc,
                 @EndsAtUtc, @Capacity, @CreatedAtUtc, @IsCancelled);
            """;
        command.AddParameter("@Id", appEvent.Id, DbType.Guid);
        command.AddParameter("@OrganizerId", appEvent.OrganizerId, DbType.Guid);
        command.AddParameter("@Title", appEvent.Title, DbType.String);
        command.AddParameter("@Description", appEvent.Description, DbType.String);
        command.AddParameter("@Visibility", appEvent.Visibility.ToString(), DbType.String);
        command.AddParameter("@GroupId", appEvent.GroupId, DbType.Guid);
        command.AddParameter("@LocationName", appEvent.LocationName, DbType.String);
        command.AddParameter("@StartsAtUtc", appEvent.StartsAtUtc, DbType.DateTimeOffset);
        command.AddParameter("@EndsAtUtc", appEvent.EndsAtUtc, DbType.DateTimeOffset);
        command.AddParameter("@Capacity", appEvent.Capacity, DbType.Int32);
        command.AddParameter("@CreatedAtUtc", appEvent.CreatedAtUtc, DbType.DateTimeOffset);
        command.AddParameter("@IsCancelled", appEvent.IsCancelled, DbType.Boolean);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<EventJoinResult> JoinAsync(
        Guid eventId,
        Guid userId,
        DateTimeOffset joinedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var transaction = await connection.BeginTransactionAsync(IsolationLevel.Serializable, cancellationToken);

        var status = await GetJoinStatusAsync(connection, transaction, eventId, cancellationToken);

        if (status.Result is not EventJoinResult.Success)
        {
            await transaction.RollbackAsync(cancellationToken);
            return status.Result;
        }

        var insertResult = await InsertParticipantAsync(connection, transaction, eventId, userId, joinedAtUtc, cancellationToken);
        await transaction.CommitAsync(cancellationToken);

        return insertResult;
    }

    private static async Task<(EventJoinResult Result, int? Capacity, int ParticipantCount)> GetJoinStatusAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid eventId,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            SELECT
                e.Capacity,
                e.IsCancelled,
                (
                    SELECT COUNT(1)
                    FROM events.EventParticipants ep
                    WHERE ep.EventId = e.Id
                ) AS ParticipantCount
            FROM events.Events e
            WHERE e.Id = @EventId;
            """;
        command.AddParameter("@EventId", eventId, DbType.Guid);

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);

        if (!await reader.ReadAsync(cancellationToken))
        {
            return (EventJoinResult.NotFound, null, 0);
        }

        if (reader.GetBoolean("IsCancelled"))
        {
            return (EventJoinResult.Cancelled, null, 0);
        }

        var capacity = reader.IsDBNull("Capacity") ? (int?)null : reader.GetInt32("Capacity");
        var participantCount = reader.GetInt32("ParticipantCount");

        if (capacity is not null && participantCount >= capacity.Value)
        {
            return (EventJoinResult.CapacityReached, capacity, participantCount);
        }

        return (EventJoinResult.Success, capacity, participantCount);
    }

    private static async Task<EventJoinResult> InsertParticipantAsync(
        DbConnection connection,
        DbTransaction transaction,
        Guid eventId,
        Guid userId,
        DateTimeOffset joinedAtUtc,
        CancellationToken cancellationToken)
    {
        await using var command = connection.CreateCommand();
        command.Transaction = transaction;
        command.CommandText = """
            IF EXISTS (
                SELECT 1
                FROM events.EventParticipants
                WHERE EventId = @EventId AND UserId = @UserId)
            BEGIN
                SELECT CAST(0 AS int);
            END
            ELSE
            BEGIN
                INSERT INTO events.EventParticipants (EventId, UserId, JoinedAtUtc)
                VALUES (@EventId, @UserId, @JoinedAtUtc);

                SELECT CAST(1 AS int);
            END;
            """;
        command.AddParameter("@EventId", eventId, DbType.Guid);
        command.AddParameter("@UserId", userId, DbType.Guid);
        command.AddParameter("@JoinedAtUtc", joinedAtUtc, DbType.DateTimeOffset);

        var inserted = Convert.ToInt32(await command.ExecuteScalarAsync(cancellationToken));
        return inserted == 1 ? EventJoinResult.Success : EventJoinResult.AlreadyJoined;
    }

    private static Event ReadEvent(DbDataReader reader)
    {
        return Event.Rehydrate(
            reader.GetGuid("Id"),
            reader.GetGuid("OrganizerId"),
            reader.GetString("Title"),
            reader.IsDBNull("Description") ? null : reader.GetString("Description"),
            Enum.Parse<EventVisibility>(reader.GetString("Visibility")),
            reader.IsDBNull("GroupId") ? null : reader.GetGuid("GroupId"),
            reader.IsDBNull("LocationName") ? null : reader.GetString("LocationName"),
            reader.GetDateTimeOffset("StartsAtUtc"),
            reader.GetDateTimeOffset("EndsAtUtc"),
            reader.IsDBNull("Capacity") ? (int?)null : reader.GetInt32("Capacity"),
            reader.GetInt32("ParticipantCount"),
            reader.GetDateTimeOffset("CreatedAtUtc"),
            reader.GetBoolean("IsCancelled"));
    }

    private const string EventSelectSql = """
        SELECT
            e.Id,
            e.OrganizerId,
            e.Title,
            e.Description,
            e.Visibility,
            e.GroupId,
            e.LocationName,
            e.StartsAtUtc,
            e.EndsAtUtc,
            e.Capacity,
            e.CreatedAtUtc,
            e.IsCancelled,
            COUNT(ep.UserId) AS ParticipantCount
        FROM events.Events e
        LEFT JOIN events.EventParticipants ep ON ep.EventId = e.Id

        """;
}
