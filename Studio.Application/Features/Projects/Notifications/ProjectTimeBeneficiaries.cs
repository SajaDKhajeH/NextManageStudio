using Studio.Application.Dtos;
using Studio.Domain.Enums;
using Studio.Domain.NotifyHelper;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Projects.Notifications;

/// <summary>
/// Recipients and text of a <see cref="NotificationTemplateKeys.ProjectBeneficiaryReminder"/> queue row staged per
/// project time by <see cref="ProjectNotifications"/>. Shared by the SMS worker (delivery) and the queue preview so the
/// two cannot disagree. Read-only; tenant filters are bypassed (the worker has no request tenant), so every query
/// carries an explicit tenant predicate.
/// </summary>
public static class ProjectTimeBeneficiaries
{
    public sealed record Plan(long ProjectId, string Text, IReadOnlyList<PersonForSendSMS> Persons);

    /// <returns>The plan, or the reason the row must be cancelled.</returns>
    public static async Task<(Plan Plan, string CancelReason)> ResolveAsync(
        IStudioUnitOfWork uow, int tenantId, long projectTimeId, string templateText, CancellationToken ct)
    {
        var time = await uow.ProjectTimes.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == projectTimeId && x.TenantId == tenantId)
            .Select(x => new
            {
                x.Deleted,
                x.ProjectId,
                ProjectDeleted = x.Project.Deleted,
                x.Project.FamilyId,
                x.StaffsActive,
                x.Date,
                x.Time,
                LocationTitle = x.Location.Title,
                HallTitle = x.Hall.Title,
                StaffIds = x.Staffs.Where(s => !s.Deleted).Select(s => s.StaffUserRoleId).ToList()
            }).SingleOrDefaultAsync(ct);
        if (time == null || time.Deleted)
            return (null, "زمان پروژه حذف شده است");
        if (time.ProjectDeleted)
            return (null, "پروژه حذف شده است");
        if (!time.StaffsActive || time.StaffIds.Count == 0)
            return (null, "برای این زمان پروژه عوامل فعالی ثبت نشده است");
        if (string.IsNullOrWhiteSpace(time.Date) || time.Date.ToMiladi().Date < DateTime.Now.Date)
            return (null, "زمان پروژه گذشته است");

        var family = await uow.Families.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == time.FamilyId && x.TenantId == tenantId)
            .Select(x => new
            {
                x.Title,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return (null, "خانواده پروژه یافت نشد");

        var projectType = string.Join(",", await uow.ProjectProjectTypes.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.ProjectId == time.ProjectId)
            .Select(x => x.ProjectType.Title)
            .ToListAsync(ct));

        var persons = (await uow.UserRoles.IgnoreQueryFilters().AsNoTracking()
                .Where(x => time.StaffIds.Contains(x.Id) && x.TenantId == tenantId && !x.Deleted)
                .Select(x => new PersonForSendSMS
                {
                    UserRoleId = x.Id,
                    Id = x.UserId,
                    Mobile = x.User.Mobile,
                    FamilyTitle = family.Title,
                    TenantId = x.TenantId,
                    PersonTitle = x.User.FirstName + " " + x.User.LastName
                }).ToListAsync(ct))
            .Where(x => x.Mobile.IsValidMobile())
            .GroupBy(x => x.Id).Select(g => g.First()) // one SMS per person even with two roles on the time
            .ToList();

        var text = ProjectBeneficiaries.GenerateText(templateText, family.Title, time.Date, time.Time.ToTime(),
            time.LocationTitle, time.HallTitle, projectType, NotificationTemplateKeyWords.PersonTitle,
            family.FatherMobile, family.MotherMobile);
        return (new Plan(time.ProjectId, text, persons), null);
    }
}
