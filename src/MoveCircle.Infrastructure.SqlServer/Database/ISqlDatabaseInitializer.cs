namespace MoveCircle.Infrastructure.SqlServer.Database;

public interface ISqlDatabaseInitializer
{
    Task InitializeAsync(CancellationToken cancellationToken);
}
