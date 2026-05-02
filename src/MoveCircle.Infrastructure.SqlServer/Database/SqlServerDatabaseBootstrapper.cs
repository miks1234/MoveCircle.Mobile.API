using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;

namespace MoveCircle.Infrastructure.SqlServer.Database;

internal sealed class SqlServerDatabaseBootstrapper : ISqlDatabaseBootstrapper
{
    private readonly SqlServerOptions options;

    public SqlServerDatabaseBootstrapper(IOptions<SqlServerOptions> options)
    {
        this.options = options.Value;
    }

    public async Task EnsureDatabaseAsync(CancellationToken cancellationToken)
    {
        var builder = new SqlConnectionStringBuilder(options.ConnectionString);
        var databaseName = builder.InitialCatalog;

        if (string.IsNullOrWhiteSpace(databaseName))
        {
            throw new InvalidOperationException("The SQL Server connection string must include a database name.");
        }

        builder.InitialCatalog = "master";

        await using var connection = new SqlConnection(builder.ConnectionString);
        await connection.OpenAsync(cancellationToken);

        await using var command = connection.CreateCommand();
        command.CommandText = $"""
            IF DB_ID(@DatabaseName) IS NULL
            BEGIN
                EXEC(N'CREATE DATABASE {EscapeIdentifier(databaseName)}');
            END
            """;
        command.Parameters.Add(new SqlParameter("@DatabaseName", databaseName));

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private static string EscapeIdentifier(string value)
    {
        return $"[{value.Replace("]", "]]", StringComparison.Ordinal)}]";
    }
}
