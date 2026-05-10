using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Posts.Infrastructure.Persistence;

namespace MoveCircle.Modules.Posts.Infrastructure;

internal sealed class PostsModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly PostsDbContext dbContext;

    public PostsModuleDatabaseMigrator(PostsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Posts";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
