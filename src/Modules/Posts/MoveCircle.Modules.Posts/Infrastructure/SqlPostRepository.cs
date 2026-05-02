using System.Data;
using System.Data.Common;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Posts.Application;
using MoveCircle.Modules.Posts.Domain;

namespace MoveCircle.Modules.Posts.Infrastructure;

internal sealed class SqlPostRepository : IPostRepository
{
    private readonly ISqlConnectionFactory connectionFactory;

    public SqlPostRepository(ISqlConnectionFactory connectionFactory)
    {
        this.connectionFactory = connectionFactory;
    }

    public async Task<IReadOnlyCollection<Post>> ListAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT Id, AuthorId, Body, CreatedAtUtc, UpdatedAtUtc, IsDeleted
            FROM posts.Posts
            WHERE IsDeleted = 0
            ORDER BY CreatedAtUtc DESC;
            """;

        var posts = new List<Post>();
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            posts.Add(ReadPost(reader));
        }

        return posts;
    }

    public async Task<Post?> GetByIdAsync(Guid id, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            SELECT Id, AuthorId, Body, CreatedAtUtc, UpdatedAtUtc, IsDeleted
            FROM posts.Posts
            WHERE Id = @Id AND IsDeleted = 0;
            """;
        command.AddParameter("@Id", id, DbType.Guid);

        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        return await reader.ReadAsync(cancellationToken) ? ReadPost(reader) : null;
    }

    public async Task AddAsync(Post post, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            INSERT INTO posts.Posts (Id, AuthorId, Body, CreatedAtUtc, UpdatedAtUtc, IsDeleted)
            VALUES (@Id, @AuthorId, @Body, @CreatedAtUtc, @UpdatedAtUtc, @IsDeleted);
            """;
        command.AddParameter("@Id", post.Id, DbType.Guid);
        command.AddParameter("@AuthorId", post.AuthorId, DbType.Guid);
        command.AddParameter("@Body", post.Body, DbType.String);
        command.AddParameter("@CreatedAtUtc", post.CreatedAtUtc, DbType.DateTimeOffset);
        command.AddParameter("@UpdatedAtUtc", post.UpdatedAtUtc, DbType.DateTimeOffset);
        command.AddParameter("@IsDeleted", post.IsDeleted, DbType.Boolean);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static Post ReadPost(DbDataReader reader)
    {
        return Post.Rehydrate(
            reader.GetGuid("Id"),
            reader.GetGuid("AuthorId"),
            reader.GetString("Body"),
            reader.GetDateTimeOffset("CreatedAtUtc"),
            reader.IsDBNull("UpdatedAtUtc") ? null : reader.GetDateTimeOffset("UpdatedAtUtc"),
            reader.GetBoolean("IsDeleted"));
    }
}
