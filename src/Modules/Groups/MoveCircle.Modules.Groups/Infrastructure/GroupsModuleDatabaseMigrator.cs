using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Groups.Infrastructure.Persistence;

namespace MoveCircle.Modules.Groups.Infrastructure;

internal sealed class GroupsModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly GroupsDbContext dbContext;

    public GroupsModuleDatabaseMigrator(GroupsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Groups";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
