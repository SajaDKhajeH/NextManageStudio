using Studio.Shared.Dtos;

namespace Studio.Application.Features.Tenants.Queries.GetTenants;

public class GetTenantsHandler(IStudioUnitOfWork uow)
: IRequestHandler<GetTenantsQuery, PaginatedResultDto<TenantDto>>
{
    public async Task<PaginatedResultDto<TenantDto>> Handle(
        GetTenantsQuery request,
        CancellationToken ct)
    {
        var filteredTenants = uow.Tenants
            .Where(x => string.IsNullOrEmpty(request.SearchText) ||
            x.FullName.Contains(request.SearchText) ||
            x.DomainName.Contains(request.SearchText) ||
            (x.Mobile ?? "").Contains(request.SearchText));

        var totalCount = await filteredTenants.CountAsync(ct);
        var tenants = await filteredTenants
                .OrderByDescending(x => x.CreationTime)
                .Skip(request.PageIndex * request.PageSize)
                .Take(request.PageSize)
            .Select(x => new TenantDto
            {
                Id = x.Id,
                FullName = x.FullName,
                Mobile = x.Mobile,
                IsActive = x.Active,
                Address = x.Address,
                BusinessName = x.BusinessName,
                DomainName = x.DomainName,
                Tel = x.Tel,
                WebsiteUrl = x.WebsiteUrl,
                BookingUrl = x.BookingUrl,
                BirthDate = TenantBirthDate.Format(x.BirthDate)
            }).ToListAsync(ct);

        return new PaginatedResultDto<TenantDto>()
        {
            Items = tenants,
            TotalCount = totalCount,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize
        };
    }
}