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

        var keys = PerProjectTypeTemplateKeys.All;

        var globals = await uow.NotificationTemplates
            .AsNoTracking()
            .Where(x => keys.Contains(x.Key))
            .OrderBy(x => x.Priority)
            .ThenBy(x => x.Id)
            .Select(x => new { x.Key, x.Title, x.Keywords, x.TemplateText, x.Active, x.SendToMother, x.SendToFather, x.SendHoursToEvent })
            .ToListAsync(ct);

        var overrides = await uow.ProjectTypeNotificationTemplates
            .AsNoTracking()
            .Where(x => x.ProjectTypeId == request.ProjectTypeId)
            .Select(x => new { x.Key, x.TemplateText, x.Active, x.SendToMother, x.SendToFather, x.SendHoursToEvent })
            .ToListAsync(ct);

        var templates = keys.Select(key =>
        {
            var global = globals.FirstOrDefault(x => x.Key == key);
            var custom = overrides.FirstOrDefault(x => x.Key == key);
            var textOnly = ScheduleNotificationPlan.DepositKeys.Contains(key);
            return new ProjectTypeTemplateDto
            {
                Key = key,
                Title = global?.Title ?? key,
                Keywords = ParseKeywords(global?.Keywords),
                IsCustomized = custom != null,
                IsTextOnly = textOnly,
                Active = textOnly || (custom?.Active ?? global?.Active ?? false),
                SendToMother = textOnly || (custom?.SendToMother ?? global?.SendToMother ?? true),
                SendToFather = textOnly || (custom?.SendToFather ?? global?.SendToFather ?? true),
                Text = custom?.TemplateText ?? global?.TemplateText ?? string.Empty,
                CanSetSendHoursToEvent = key == NotificationTemplateKeys.ScheduleReminder,
                SendHoursToEvent = key == NotificationTemplateKeys.ScheduleReminder
                    ? custom?.SendHoursToEvent ?? global?.SendHoursToEvent ?? 0 : 0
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
