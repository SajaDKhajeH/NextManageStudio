using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Services.Payments;

public class ShortUrlFactory(ICurrentTenantService currentTenantService) : IShortUrlFactory
{
    public string BuildUrl(Guid token, ShortUrlTypes shortUrlType)
    {
        return $"{currentTenantService.CurrentTenant.Domain}/r?r={token}&t={shortUrlType}";
    }
}