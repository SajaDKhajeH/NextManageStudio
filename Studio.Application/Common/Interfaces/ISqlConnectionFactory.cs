using System.Data.Common;

namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Creates opened ADO.NET connections for Dapper read models.
/// The caller owns the returned connection and must dispose it:
/// <c>await using var conn = await factory.CreateOpenConnectionAsync(ct);</c>
/// </summary>
public interface ISqlConnectionFactory
{
    Task<DbConnection> CreateOpenConnectionAsync(CancellationToken cancellationToken);
}
