namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;

public record GetTemplateQuery(Guid Id) : IRequest<Result<GetTemplateDto>>;
