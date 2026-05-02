using System.Data;
using System.Data.Common;

namespace MoveCircle.Infrastructure.SqlServer.Database;

public static class SqlCommandExtensions
{
    public static DbParameter AddParameter(
        this DbCommand command,
        string name,
        object? value,
        DbType? dbType = null)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.Value = value ?? DBNull.Value;

        if (dbType is not null)
        {
            parameter.DbType = dbType.Value;
        }

        command.Parameters.Add(parameter);
        return parameter;
    }
}
