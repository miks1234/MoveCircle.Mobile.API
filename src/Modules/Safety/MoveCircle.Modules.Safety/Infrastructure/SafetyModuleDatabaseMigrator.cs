using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Safety.Infrastructure.Persistence;

namespace MoveCircle.Modules.Safety.Infrastructure;

internal sealed class SafetyModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly SafetyDbContext dbContext;

    public SafetyModuleDatabaseMigrator(SafetyDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Safety";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
