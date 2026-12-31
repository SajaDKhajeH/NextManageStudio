using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Flows;
using Studio.Domain.Entities.Flows;
using Studio.Domain.ValueObjects;
using Studio.Shared.Dtos;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.NotificationSchedules.Queries.GetNotificationSchedules;

public class GetNotificationSchedulesQueryHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    IFlowStore flows
) : IRequestHandler<GetNotificationSchedulesQuery, PaginatedResultDto<GetNotificationSchedulesDto>>
{
    public async Task<PaginatedResultDto<GetNotificationSchedulesDto>> Handle(GetNotificationSchedulesQuery request,
        CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;

        var notifQuery = uow.NotificationSchedules
            .IgnoreQueryFilters()
            .Where(x => x.TenantId == tenantId && x.Deleted == false)
            .Where(x => x.Canceled == false)
            .Where(x => x.SentAt == null)
            .AsQueryable();

        if (request.NotificationTemplateId.HasValue)
        {
            notifQuery = notifQuery.Where(x => x.TemplateId == request.NotificationTemplateId);
        }

        var fromDate = new PersianDate(request.FromDate);
        if (fromDate.HasDate && fromDate.IsValidDate)
        {
            var miladi = fromDate.MiladiDate;
            notifQuery = notifQuery.Where(x => x.SendAt >= miladi);
        }

        var toDate = new PersianDate(request.ToDate);
        if (toDate.HasDate && toDate.IsValidDate)
        {
            var miladi = toDate.MiladiDate;
            notifQuery = notifQuery.Where(x => x.SendAt <= miladi);
        }

        var totalCount = await notifQuery.CountAsync(ct);

        var data = await notifQuery
            .OrderByDescending(f => f.SendAt)
            .Skip(request.PageIndex * request.PageSize)
            .Take(request.PageSize)
            .Select(x => new
            {
                x.Id,
                x.EntityName,
                x.EntityId,
                x.SendAt,
                x.CreationTime,
                TemplateTitle = x.Template.Title,
                x.TemplateKey,
                x.FlowActionId
            }).ToListAsync(ct);

        // One query for all project titles on this page (instead of a blocking query per row).
        var projectIds = data
            .Where(x => x.EntityName == "Project")
            .Select(x => x.EntityId)
            .Distinct()
            .ToList();
        var scheduleIds = data
            .Where(x => x.EntityName == "Schedule")
            .Select(x => x.EntityId)
            .Distinct()
            .ToList();
        var projectTimeIds = data
            .Where(x => x.EntityName == "ProjectTime")
            .Select(x => x.EntityId)
            .Distinct()
            .ToList();

        var projectTitles = await uow.Projects
            .Include(p => p.ProjectProjectTypes).ThenInclude(pty => pty.ProjectType)
            .Include(p => p.Family)
            .AsNoTracking()
            .Where(p => projectIds.Contains(p.Id))
            .ToDictionaryAsync(p => p.Id, p => $"{p.Family.Title}({string.Join("-", p.ProjectProjectTypes.Select(x => x.ProjectType.Title))})", ct);

        var scheduleTitles = await uow.Schedules
            .Include(s => s.Family)
            .AsNoTracking()
            .Where(s => scheduleIds.Contains(s.Id))
            .ToDictionaryAsync(p => p.Id, p => $"{p.Family.Title}({p.Date}-{p.Time.ToTime("")})", ct);

        // Project-beneficiary reminder: family, appointment date/time, location and hall.
        var projectTimeTitles = await uow.ProjectTimes
            .Include(x => x.Project).ThenInclude(p => p.Family)
            .Include(x => x.Location)
            .Include(x => x.Hall)
            .AsNoTracking()
            .Where(x => projectTimeIds.Contains(x.Id))
            .ToDictionaryAsync(x => x.Id,
                x => $"{x.Project.Family.Title}-{x.Date}-{x.Time.ToTime("")}-{x.Location.Title}-{x.Hall.Title}", ct);

        // SMS of a flow: the flow's title and the family it is about.
        var runLabels = await flows.RunLabelsAsync(data.Where(x => x.EntityName == nameof(FlowRun)).Select(x => x.EntityId).Distinct().ToList(), ct);
        var flowTitles = data.Exists(x => x.FlowActionId != null)
            ? (await flows.ListAsync(enabledOnly: false, ct)).SelectMany(f => f.Actions.Select(a => (a.Id, f.Title))).ToDictionary(x => x.Id, x => x.Title)
            : [];
        string TitleOf(string templateKey, string templateTitle, long? flowActionId)
            => flowActionId is { } action ? $"روند «{flowTitles.GetValueOrDefault(action, "حذف‌شده")}»"
                : templateKey != null ? Schedules.Notifications.ScheduleMessageCatalog.TitleOf(templateKey) : templateTitle;

        // "(label)" suffix; omitted entirely when there is nothing to show.
        string TitleSuffix(string entityName, long entityId)
        {
            var label =
                entityName == "Project" ? projectTitles.GetValueOrDefault(entityId) :
                entityName == "Schedule" ? scheduleTitles.GetValueOrDefault(entityId) :
                entityName == "ProjectTime" ? projectTimeTitles.GetValueOrDefault(entityId) :
                entityName == nameof(FlowRun) ? runLabels.GetValueOrDefault(entityId) :
                entityName;
            return string.IsNullOrEmpty(label) ? "" : $"[{label}]";
        }

        var notifications = data.Select(x => new GetNotificationSchedulesDto
        {
            Id = x.Id,
            SendAtDate = x.SendAt.ToShamsi() +
                         (x.SendAt.TimeOfDay == TimeSpan.Zero ? "" : "-" + x.SendAt.TimeOfDay.ToTime()),
            CreationDate = x.CreationTime.ToShamsi() + "-" + x.CreationTime.TimeOfDay.ToTime(),
            Title = TitleOf(x.TemplateKey, x.TemplateTitle, x.FlowActionId) + TitleSuffix(x.EntityName, x.EntityId)
        }).ToList();

        return new PaginatedResultDto<GetNotificationSchedulesDto>
        {
            Items = notifications,
            PageIndex = request.PageIndex,
            PageSize = request.PageSize,
            TotalCount = totalCount
        };
    }
}