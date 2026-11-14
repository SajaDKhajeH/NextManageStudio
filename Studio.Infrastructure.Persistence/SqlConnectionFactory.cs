using Microsoft.Data.SqlClient;
using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Persistence.Options;
using System.Data.Common;

namespace Studio.Infrastructure.Persistence;

/// <summary>Stateless, thread-safe factory (registered as singleton). Connections are pooled by SqlClient.</summary>
internal sealed class SqlConnectionFactory(IOptions<DatabaseOptions> options) : ISqlConnectionFactory
{
    private readonly string _connectionString = options.Value.ConnectionString;

    public async Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken)
    {
        var connection = new SqlConnection(_connectionString);
        try
        {
            await connection.OpenAsync(cancellationToken);
            return connection;
        }
        catch
        {
            await connection.DisposeAsync();
            throw;
        }
    }
}
