namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;

public record GetTemplateQuery(long Id) : IRequest<Result<GetTemplateDto>>;
