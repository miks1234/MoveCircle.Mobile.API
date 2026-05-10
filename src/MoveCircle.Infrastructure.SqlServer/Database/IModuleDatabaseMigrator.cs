namespace MoveCircle.Infrastructure.SqlServer.Database;

public interface IModuleDatabaseMigrator
{
    string ModuleName { get; }

    Task MigrateAsync(CancellationToken cancellationToken);
}
