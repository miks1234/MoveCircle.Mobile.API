using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Notifications.Infrastructure.Persistence;

namespace MoveCircle.Modules.Notifications.Infrastructure;

internal sealed class NotificationsModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly NotificationsDbContext dbContext;

    public NotificationsModuleDatabaseMigrator(NotificationsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Notifications";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
