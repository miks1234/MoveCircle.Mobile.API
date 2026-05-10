using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using MoveCircle.Modules.Posts.Infrastructure.Persistence;

#nullable disable

namespace MoveCircle.Modules.Posts.Migrations;

[DbContext(typeof(PostsDbContext))]
[Migration("20260507120000_InitialPosts")]
public partial class InitialPosts : Migration
{
    protected override void Up(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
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
            """);
    }

    protected override void Down(MigrationBuilder migrationBuilder)
    {
        migrationBuilder.Sql("""
            IF OBJECT_ID(N'posts.Posts', N'U') IS NOT NULL
                DROP TABLE posts.Posts;
            """);
    }
}
