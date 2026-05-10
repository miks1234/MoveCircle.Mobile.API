using Microsoft.EntityFrameworkCore;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Events.Infrastructure.Persistence;

namespace MoveCircle.Modules.Events.Infrastructure;

internal sealed class EventsModuleDatabaseMigrator : IModuleDatabaseMigrator
{
    private readonly EventsDbContext dbContext;

    public EventsModuleDatabaseMigrator(EventsDbContext dbContext)
    {
        this.dbContext = dbContext;
    }

    public string ModuleName => "Events";

    public Task MigrateAsync(CancellationToken cancellationToken)
    {
        return dbContext.Database.MigrateAsync(cancellationToken);
    }
}
