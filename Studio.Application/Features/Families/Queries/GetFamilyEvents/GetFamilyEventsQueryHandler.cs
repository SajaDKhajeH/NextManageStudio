using Dapper;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Extentions;
using System.Data;

namespace Studio.Application.Features.Families.Queries.GetFamilyEvents;

public class GetFamilyEventsQueryHandler(IDbConnection dbConnection, ICurrentTenantService tenantService) : IRequestHandler<GetFamilyEventsQuery, List<GetFamilyEventsDto>>
{
    public async Task<List<GetFamilyEventsDto>> Handle(GetFamilyEventsQuery request, CancellationToken cancellationToken)
    {
        var today = DateTime.Today;
        var next10Days = today.AddDays(10);

        var todayShamsi = today.ToShamsi();
        var next10DaysShamsi = next10Days.ToShamsi();
        var parameters = new
        {
            TenantId = tenantService.CurrentTenant.TenantId,
            TodaySh = today.ToShamsi(),
            NextNDays = next10Days,
            NextNDaysSh = next10Days.ToShamsi()
        };
        var result = await dbConnection.QueryAsync<GetFamilyEventsDto>(
            "base.usp_FamilyChild_LunarCalendar",
            parameters,
            commandType: CommandType.StoredProcedure
        );
        return result.ToList();
    }
}
