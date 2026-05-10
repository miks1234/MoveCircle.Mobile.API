using Microsoft.Extensions.DependencyInjection;
using MoveCircle.Infrastructure.SqlServer.Database;

namespace MoveCircle.Infrastructure.SqlServer;

public static class SqlServerDatabaseInitializationExtensions
{
    public static async Task InitializeSqlServerDatabaseAsync(
        this IServiceProvider serviceProvider,
        CancellationToken cancellationToken = default)
    {
        using var scope = serviceProvider.CreateScope();
        var services = scope.ServiceProvider;

        var bootstrapper = services.GetRequiredService<ISqlDatabaseBootstrapper>();
        await bootstrapper.EnsureDatabaseAsync(cancellationToken);

        foreach (var initializer in services.GetServices<ISqlDatabaseInitializer>())
        {
            await initializer.InitializeAsync(cancellationToken);
        }

        foreach (var migrator in services.GetServices<IModuleDatabaseMigrator>())
        {
            await migrator.MigrateAsync(cancellationToken);
        }
    }
}
