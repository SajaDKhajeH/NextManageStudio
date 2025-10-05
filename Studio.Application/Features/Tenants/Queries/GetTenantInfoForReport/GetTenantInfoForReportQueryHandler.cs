using Studio.Application.Common.Interfaces;
using Studio.Domain.Repositories;
using Studio.Domain.ValueObjects;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Tenants.Queries.GetTenantInfoForReport;

public class GetTenantInfoForReportQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService tenantService,
    ISettingRepo settingRepo
    ) : IRequestHandler<GetTenantInfoForReportQuery, Result<GetTenantInfoForReportDto>>
{
    public async Task<Result<GetTenantInfoForReportDto>> Handle(GetTenantInfoForReportQuery request, CancellationToken ct)
    {
        string[] keys =
        [
            SettingKeys.IsToman
        ];
        var settings = await settingRepo.GetSettingsAsync(keys, ct);

        var tenant = await uow.Tenants
        .Where(x => x.Id == tenantService.CurrentTenant.TenantId)
        .Select(x => new
        {
            x.BusinessName,
            Address = x.Address ?? "",
            x.Tel
            
        }).SingleAsync(ct);

        bool isToman = settings.Where(x => x.Key == SettingKeys.IsToman).Single().Value == "1";
        var data = new GetTenantInfoForReportDto
            (
                tenant.BusinessName,
                tenant.Address,
                tenant.Tel,
                isToman
            );

        return Result<GetTenantInfoForReportDto>.Ok(data);
    }
}