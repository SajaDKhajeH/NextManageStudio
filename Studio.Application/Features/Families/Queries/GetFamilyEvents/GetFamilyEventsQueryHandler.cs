using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Families.Queries.GetFamilyEvents;

public class GetFamilyEventsQueryHandler(
    IFamilyEventsReader reader,
    ICurrentTenantService tenantService
    ) : IRequestHandler<GetFamilyEventsQuery, List<GetFamilyEventsDto>>
{
    public async Task<List<GetFamilyEventsDto>> Handle(GetFamilyEventsQuery request, CancellationToken cancellationToken)
    {
        var today = DateTime.Today;
        var next10Days = today.AddDays(10);
        
        return await reader.GetUpcomingEventsAsync(
               tenantService.CurrentTenant.TenantId,
               today,
               next10Days,
               cancellationToken);

    }
}
