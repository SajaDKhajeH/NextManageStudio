using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Tenants.Queries.GetTenantInfoForReport;

public class GetTenantInfoForReportQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService) : IRequestHandler<GetTenantInfoForReportQuery, Result<GetTenantInfoForReportDto>>
{
    public async Task<Result<GetTenantInfoForReportDto>> Handle(GetTenantInfoForReportQuery request, CancellationToken ct)
    {
        var data = await uow.Tenants
        .Where(x => x.Id == tenantService.CurrentTenant.TenantId)
        .Select(x => new GetTenantInfoForReportDto
        (
            x.BusinessName,
            x.Address ?? ""
        )).SingleAsync(ct);

        return Result<GetTenantInfoForReportDto>.Ok(data);
    }
}