namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;

public record GetTemplateQuery(int Id) : IRequest<Result<GetTemplateDto>>;
