using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Users.Infrastructure.Persistence;

namespace MoveCircle.Modules.Users.Infrastructure;

internal sealed class UsersModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly UsersDbContext dbContext;

    public UsersModuleDatabaseMigrator(UsersDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Users";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
