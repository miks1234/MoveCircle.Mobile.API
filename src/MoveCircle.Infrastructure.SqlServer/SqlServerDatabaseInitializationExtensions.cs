using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;
using MoveCircle.Modules.Events.Infrastructure.Persistence;

namespace MoveCircle.Infrastructure.SqlServer;

public static class SqlServerDatabaseInitializationExtensions
{
    public static async Task InitializeSqlServerDatabaseAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var db = scope.ServiceProvider.GetRequiredService<EventsDbContext>();
        db.Database.Migrate();

        var bootstrapper = services.GetRequiredService<ISqlDatabaseBootstrapper>();
        await bootstrapper.EnsureDatabaseAsync(cancellationToken);

        foreach (var initializer in services.GetServices<ISqlDatabaseInitializer>())
        {
            await initializer.InitializeAsync(cancellationToken);
        }
    }
}
