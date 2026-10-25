namespace Studio.Application.Features.NotificationTemplates.Queries.GetProjectTypeTemplates;

public class GetProjectTypeTemplatesQuery : IRequest<Result<List<ProjectTypeTemplateDto>>>
{
    public long ProjectTypeId { get; set; }
}

public class ProjectTypeTemplateDto
{
    public string Key { get; set; }
    public string Title { get; set; }
    public string Keywords { get; set; }

    /// <summary>
    /// متن قالب سراسری (پیش‌فرض) برای نمایش
    /// </summary>
    public string GlobalText { get; set; }
    public bool GlobalActive { get; set; }

    /// <summary>
    /// شناسه قالب اختصاصی این نوع پروژه (اگر ساخته شده باشد)
    /// </summary>
    public long? CustomTemplateId { get; set; }
    public string CustomText { get; set; }
    public bool? CustomActive { get; set; }
}
