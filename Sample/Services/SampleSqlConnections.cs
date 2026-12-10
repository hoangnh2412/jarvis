using System.Data.Common;
using Platform.ORM.Dapper;

namespace Sample.Services;

public static class SampleSqlConnections
{
    /// <summary>Mở connection dạng <see cref="DbConnection"/> (để <c>await using</c>); factory trả kiểu khác ⇒ lỗi cấu hình.</summary>
    public static async Task<DbConnection> OpenDbConnectionAsync(
        this ISqlConnectionFactory connections,
        CancellationToken cancellationToken)
    {
        var connection = await connections.OpenAsync(cancellationToken).ConfigureAwait(false);
        if (connection is DbConnection dbConnection)
            return dbConnection;

        connection.Dispose();
        throw new InvalidOperationException("ISqlConnectionFactory must return a DbConnection for async disposal.");
    }
}
