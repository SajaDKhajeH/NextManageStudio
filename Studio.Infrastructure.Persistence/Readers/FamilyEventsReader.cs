using System.Data;
using Dapper;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Families.Queries.GetFamilyEvents;
using Studio.Application.Features.Families;
using Studio.Shared.Extentions;

namespace Studio.Infrastructure.Persistence.Readers;

public class FamilyEventsReader : IFamilyEventsReader
{
    private readonly ISqlConnectionFactory _connectionFactory;

    public FamilyEventsReader(ISqlConnectionFactory connectionFactory)
    {
        _connectionFactory = connectionFactory;
    }

    public async Task<List<GetFamilyEventsDto>> GetUpcomingEventsAsync(
        int tenantId,
        DateTime fromDate,
        DateTime toDate,
        CancellationToken cancellationToken = default)
    {
        using var conn = await _connectionFactory.CreateOpenConnectionAsync(cancellationToken);

        var parameters = new
        {
            TenantId = tenantId,
            TodaySh = fromDate.ToShamsi(),
            NextNDays = toDate,
            NextNDaysSh = toDate.ToShamsi()
        };

        var cmd = new CommandDefinition(
            "base.usp_FamilyChild_LunarCalendar",
            parameters,
            commandType: CommandType.StoredProcedure,
            cancellationToken: cancellationToken
        );

        var result = await conn.QueryAsync<GetFamilyEventsDto>(cmd);
        return result.AsList();
    }
}