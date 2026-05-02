namespace MoveCircle.Infrastructure.SqlServer.Database;

public interface ISqlDatabaseBootstrapper
{
    Task EnsureDatabaseAsync(CancellationToken cancellationToken);
}
