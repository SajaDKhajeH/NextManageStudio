using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Enums;
using System.Text.RegularExpressions;

namespace Studio.Application.Features.NotificationTemplates.Queries.GetProjectTypeTemplates;

public partial class GetProjectTypeTemplatesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetProjectTypeTemplatesQuery, Result<ProjectTypeTemplatesDto>>
{
    public async Task<Result<ProjectTypeTemplatesDto>> Handle(GetProjectTypeTemplatesQuery request, CancellationToken ct)
    {
        var projectTypeTitle = await uow.Items
            .AsNoTracking()
            .Where(x => x.Id == request.ProjectTypeId && x.CategoryId == (short)Categories.ProjectType)
            .Select(x => x.Title)
            .FirstOrDefaultAsync(ct);
        if (projectTypeTitle == null)
            return Result<ProjectTypeTemplatesDto>.NotFound("نوع پروژه یافت نشد!");

        var rows = await uow.ProjectTypeNotificationTemplates
            .AsNoTracking()
            .Where(x => x.ProjectTypeId == request.ProjectTypeId)
            .ToListAsync(ct);

        // Settings of the photo topic only; a message the topic has no row for shows the catalog defaults.
        var templates = ScheduleMessageCatalog.All.Select(definition =>
        {
            var custom = rows.FirstOrDefault(x => x.Key == definition.Key);
            var effective = ScheduleMessageCatalog.Effective(definition.Key, custom);
            var isReminder = definition.Key == NotificationTemplateKeys.ScheduleReminder;
            return new ProjectTypeTemplateDto
            {
                Key = definition.Key,
                Title = definition.Title,
                Keywords = ParseKeywords(definition.Keywords),
                IsCustomized = custom != null,
                IsTextOnly = definition.TextOnly,
                Active = effective.Active,
                SendToMother = effective.SendToMother,
                SendToFather = effective.SendToFather,
                Text = effective.TemplateText,
                CanSetSendHoursToEvent = isReminder,
                SendHoursToEvent = isReminder ? effective.SendHoursToEvent : 0
            };
        }).ToList();

        return Result<ProjectTypeTemplatesDto>.Ok(new ProjectTypeTemplatesDto
        {
            ProjectTypeId = request.ProjectTypeId,
            ProjectTypeTitle = projectTypeTitle,
            Templates = templates
        });
    }

    /// <summary>Keywords are stored as free text (e.g. "{{a}}-{{b}}"); extract the placeholders themselves.</summary>
    private static List<string> ParseKeywords(string keywords)
        => string.IsNullOrWhiteSpace(keywords)
            ? []
            : PlaceholderRegex().Matches(keywords).Select(m => m.Value).Distinct().ToList();

    [GeneratedRegex(@"\{\{[^{}]+\}\}")]
    private static partial Regex PlaceholderRegex();
}
