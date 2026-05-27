using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Advertising.Infrastructure.Persistence;

namespace MoveCircle.Modules.Advertising.Infrastructure;

internal sealed class AdvertisingModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly AdvertisingDbContext dbContext;

    public AdvertisingModuleDatabaseMigrator(AdvertisingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Advertising";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
