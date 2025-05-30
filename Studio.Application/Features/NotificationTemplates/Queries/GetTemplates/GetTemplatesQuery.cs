using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplates;

public class GetTemplatesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<GetTemplatesDto>>;
