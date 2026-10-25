namespace Studio.Application.Features.NotificationTemplates.Commands.UpsertProjectTypeTemplate;

public class UpsertProjectTypeTemplateCommand : IRequest<Result<long>>
{
    public string Key { get; set; }
    public long ProjectTypeId { get; set; }
    public string Text { get; set; }

    /// <summary>
    /// اگر true باشد این قالب اختصاصی جای قالب سراسری را می گیرد؛ در غیر این صورت قالب سراسری استفاده می شود
    /// </summary>
    public bool Active { get; set; }
}
