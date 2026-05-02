using MoveCircle.Infrastructure.SqlServer.Database;

namespace MoveCircle.Modules.Posts.Infrastructure;

internal sealed class PostsDatabaseInitializer : ISqlDatabaseInitializer
{
    private readonly ISqlConnectionFactory connectionFactory;

    public PostsDatabaseInitializer(ISqlConnectionFactory connectionFactory)
    {
        this.connectionFactory = connectionFactory;
    }

    public async Task InitializeAsync(CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.OpenConnectionAsync(cancellationToken);
        await using var command = connection.CreateCommand();

        command.CommandText = """
            IF SCHEMA_ID(N'posts') IS NULL
                EXEC(N'CREATE SCHEMA posts');

            IF OBJECT_ID(N'posts.Posts', N'U') IS NULL
            BEGIN
                CREATE TABLE posts.Posts
                (
                    Id uniqueidentifier NOT NULL CONSTRAINT PK_Posts PRIMARY KEY,
                    AuthorId uniqueidentifier NOT NULL,
                    Body nvarchar(2000) NOT NULL,
                    CreatedAtUtc datetimeoffset NOT NULL,
                    UpdatedAtUtc datetimeoffset NULL,
                    IsDeleted bit NOT NULL CONSTRAINT DF_Posts_IsDeleted DEFAULT 0
                );
            END;

            IF NOT EXISTS (
                SELECT 1
                FROM sys.indexes
                WHERE name = N'IX_Posts_AuthorId_CreatedAtUtc'
                    AND object_id = OBJECT_ID(N'posts.Posts'))
            BEGIN
                CREATE INDEX IX_Posts_AuthorId_CreatedAtUtc
                ON posts.Posts (AuthorId, CreatedAtUtc DESC);
            END;
            """;

        await command.ExecuteNonQueryAsync(cancellationToken);
    }
}
