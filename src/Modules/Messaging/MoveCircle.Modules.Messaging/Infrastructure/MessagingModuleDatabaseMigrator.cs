using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Messaging.Infrastructure.Persistence;

namespace MoveCircle.Modules.Messaging.Infrastructure;

internal sealed class MessagingModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly MessagingDbContext dbContext;

    public MessagingModuleDatabaseMigrator(MessagingDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Messaging";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
