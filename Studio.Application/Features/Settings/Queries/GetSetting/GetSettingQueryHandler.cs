using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Products.Queries.GetSetting;

namespace Studio.Application.Features.Settings.Queries.GetSetting
{
    public class GetSettingQueryHandler(IStudioUnitOfWork uow, ITenantService tenantService) : IRequestHandler<GetSettingQuery, string>
    {
        public async Task<string> Handle(GetSettingQuery request, CancellationToken cancellationToken)
        => await uow.Settings
            .Where(x => x.TenantId == tenantService.CurrentTenant.TenantId && x.Key == request.Key)
            .Select(x => x.Value)
            .FirstOrDefaultAsync(cancellationToken);
    }
}
