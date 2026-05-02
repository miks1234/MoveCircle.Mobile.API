using System.Data.Common;

namespace MoveCircle.Infrastructure.SqlServer.Database;

public interface ISqlConnectionFactory
{
    Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken);
}
