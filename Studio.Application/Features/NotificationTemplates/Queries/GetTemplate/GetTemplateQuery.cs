namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;

public class GetTemplateQuery : IRequest<Result<GetTemplateDto>>
{
    public long? Id { get; set; }
    public string? TemplateKey { get; set; }
}