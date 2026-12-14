using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Queries.GetProjectSms;

/// <summary>SMS history of one project, newest first. OTP rows are never listed.</summary>
public class GetProjectSmsQueryHandler(IStudioUnitOfWork uow, IProjectAccessService projectAccess)
    : IRequestHandler<GetProjectSmsQuery, List<GetProjectSmsDto>>
{
    private const int MaxItems = 200;

    public async Task<List<GetProjectSmsDto>> Handle(GetProjectSmsQuery request, CancellationToken ct)
    {
        // A project of a denied type (or an unknown one) has no history for this user.
        if (!(await projectAccess.CanAccessProjectAsync(request.ProjectId, ct)).Success)
            return [];

        var rows = await uow.Notifications.AsNoTracking()
            .Where(n => n.ProjectId == request.ProjectId && n.IsSms && n.OTPCode == null)
            .OrderByDescending(n => n.CreationTime)
            .ThenByDescending(n => n.Id)
            .Take(MaxItems)
            .Select(n => new
            {
                n.Id,
                n.Text,
                n.Mobile,
                Template = n.NotificationTemplate == null ? null : n.NotificationTemplate.Title,
                n.CreatedById,
                IsManual = n.TemplateId == null && n.NotificationScheduleId == null && n.InvoiceId == null && n.ScheduleId == null,
                n.CreationTime,
                n.SentTime,
                n.FailedTime,
                n.Canceled
            })
            .ToListAsync(ct);

        var creatorIds = rows.Select(r => r.CreatedById).Distinct().ToList();
        var creators = await uow.Persons.AsNoTracking()
            .Where(p => creatorIds.Contains(p.Id))
            .Select(p => new { p.Id, p.FirstName, p.LastName })
            .ToDictionaryAsync(p => p.Id, p => $"{p.FirstName} {p.LastName}".Trim(), ct);

        return rows.Select(r => new GetProjectSmsDto(
            r.Id,
            r.Text,
            r.Mobile,
            r.Template,
            r.IsManual,
            creators.TryGetValue(r.CreatedById, out var name) ? name : "سیستم",
            r.Canceled ? "canceled" : r.SentTime != null ? "sent" : r.FailedTime != null ? "failed" : "pending",
            r.CreationTime.ToShamsiWithTime(),
            r.SentTime?.ToShamsiWithTime())).ToList();
    }
}
