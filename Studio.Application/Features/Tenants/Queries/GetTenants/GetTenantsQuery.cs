using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Tenants.Queries.GetTenants;

public class GetTenantsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<TenantDto>>;