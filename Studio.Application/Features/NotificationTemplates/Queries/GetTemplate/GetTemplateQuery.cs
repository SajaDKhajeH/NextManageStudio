namespace Studio.Application.Features.NotificationTemplates.Queries.GetTemplate;

public class GetTemplateQuery : IRequest<Result<GetTemplateDto>>
{
    public long? Id { get; set; }
    public string? TemplateKey { get; set; }

    /// <summary>
    /// همراه TemplateKey: اگر قالب اختصاصی این نوع پروژه باشد همان برگردانده می شود، وگرنه قالب سراسری
    /// </summary>
    public long? ProjectTypeId { get; set; }
}