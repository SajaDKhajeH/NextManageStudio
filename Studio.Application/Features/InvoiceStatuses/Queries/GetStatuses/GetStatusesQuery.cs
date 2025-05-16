using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.InvoiceStatuses.Queries.GetStatuses;

public class GetStatusesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<GetStatusesDto>>;