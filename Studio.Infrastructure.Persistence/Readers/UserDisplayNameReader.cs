using Dapper;
using Studio.Application.Common.Interfaces;

namespace Studio.Infrastructure.Persistence.Readers;

internal sealed class UserDisplayNameReader(ISqlConnectionFactory connectionFactory) : IUserDisplayNameReader
{
    private const string Sql = """
        SELECT CONCAT(FirstName, N' ', LastName)
        FROM base.Person
        WHERE Id = @PersonId AND TenantId = @TenantId
        """;

    public async Task<string> GetFullNameAsync(long personId, int tenantId, CancellationToken cancellationToken)
    {
        await using var connection = await connectionFactory.CreateOpenConnectionAsync(cancellationToken);
        return await connection.QuerySingleOrDefaultAsync<string>(
            new CommandDefinition(Sql, new { PersonId = personId, TenantId = tenantId }, cancellationToken: cancellationToken))
            ?? string.Empty;
    }
}
