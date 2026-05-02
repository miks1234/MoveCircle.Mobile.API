using System.Data.Common;
using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace MoveCircle.Infrastructure.SqlServer.Database;

internal sealed class SqlConnectionFactory : ISqlConnectionFactory
{
    private readonly SqlServerOptions options;

    public SqlConnectionFactory(IOptions<SqlServerOptions> options)
    {
        this.options = options.Value;
    }

    public async Task<DbConnection> OpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(options.ConnectionString);
        await connection.OpenAsync(cancellationToken);
        return connection;
    }
}
