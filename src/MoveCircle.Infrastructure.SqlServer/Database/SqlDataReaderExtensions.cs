using System.Data.Common;

namespace MoveCircle.Infrastructure.SqlServer.Database;

public static class SqlDataReaderExtensions
{
    public static DateTimeOffset GetDateTimeOffset(this DbDataReader reader, string name)
    {
        return reader.GetFieldValue<DateTimeOffset>(reader.GetOrdinal(name));
    }
}
