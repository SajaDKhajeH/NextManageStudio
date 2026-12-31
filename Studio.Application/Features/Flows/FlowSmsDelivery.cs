using Studio.Application.Common.Abstractions;
using Studio.Application.Dtos;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Flows;

/// <summary>
/// Recipients and text of a queued SMS of a flow, read when it is due, so an edit of the flow or of the project counts. Shared by
/// the SMS worker and the queue preview so the two cannot disagree. Read-only; the caller has set the studio.
/// </summary>
public sealed class FlowSmsDelivery(IStudioUnitOfWork uow, IFlowStore store)
{
    public sealed record Plan(string FlowTitle, FlowActionKind Kind, long? ProjectId, long? ScheduleId, string Text, IReadOnlyList<Recipient> People);

    public sealed record Recipient(PersonForSendSMS Person, string Name, string Role);

    /// <returns>The plan, or the reason the row must be cancelled.</returns>
    public async Task<(Plan Plan, string CancelReason)> ResolveAsync(NotificationSchedule row, CancellationToken ct)
    {
        var flow = (await store.ListAsync(enabledOnly: false, ct)).FirstOrDefault(x => x.Actions.Any(a => a.Id == row.FlowActionId));
        if (flow == null)
            return (null, "این پیامک از روند برداشته شده یا خود روند حذف شده است");
        if (!flow.Enabled)
            return (null, "روند این پیامک خاموش است");
        var action = flow.Actions.First(x => x.Id == row.FlowActionId);

        // Rows older than the flows belong to the project itself.
        var run = row.EntityName == nameof(FlowRun) ? await store.GetRunAsync(row.EntityId, ct) : null;
        var projectId = run?.ProjectId ?? (row.EntityName == nameof(Project) ? row.EntityId : null);
        if (run == null && projectId == null || run?.State == FlowRunState.Undone)
            return (null, "آنچه روند را راه انداخته بود برگشته است");
        var subject = await FlowSubject.LoadAsync(uow, projectId, run?.ScheduleId, ct);
        if (subject == null)
            return (null, "پروژه یا نوبت حذف شده است");
        if (projectId != null && subject.ProjectId == null)
            return (null, "پروژه حذف شده است");
        if (subject.IsFailed && flow.Trigger is not (FlowTrigger.ScheduleCanceled or FlowTrigger.StatusReached))
            return (null, "پروژه ناموفق بسته شده است");

        var customer = action.Kind == FlowActionKind.CustomerSms;
        var step = flow.Trigger == FlowTrigger.StepReached ? (await FlowBoards.LoadAsync(uow, row.TenantId, ct)).Find(flow.StepId) : null;
        switch (flow.Trigger)
        {
            case FlowTrigger.StepReached when step is not { Usable: true }:
                return (null, "این مرحله حذف یا غیرفعال شده است");
            case FlowTrigger.StepReached when customer && subject.Steps[step.Work] != step.Id:
                return (null, "پروژه دیگر در این مرحله نیست");
            case FlowTrigger.StatusReached when customer && subject.StatusId != flow.StatusId:
                return (null, "پروژه دیگر در این وضعیت نیست");
            case FlowTrigger.DepositPaid when subject.IsCanceled:
                return (null, "نوبت کنسل شده است");
            case FlowTrigger.ScheduleCanceled when !subject.IsCanceled:
                return (null, "نوبت دیگر کنسل نیست");
        }

        var people = customer
            ? await ParentsAsync(action, subject, row.TenantId, ct)
            : await StaffAsync(action, subject, step?.Work, row.TenantId, ct);
        // Cancelled, not "sent": the flow can still send once a number is recorded and it is set off again.
        if (people.Count == 0)
            return (null, customer ? "شماره موبایل معتبری برای مشتری ثبت نشده است" : "برای پرسنل انتخاب‌شده شماره موبایل معتبری ثبت نشده است");
        return (new Plan(flow.Title, action.Kind, subject.ProjectId, subject.ScheduleId, subject.Fill(action.Text, step?.Title), people), null);
    }

    private async Task<List<Recipient>> ParentsAsync(FlowAction action, FlowSubject subject, int tenantId, CancellationToken ct)
    {
        var family = await uow.Families.AsNoTracking().Where(x => x.Id == subject.FamilyId)
            .Select(x => new
            {
                x.FatherId, FatherName = x.Father == null ? "" : x.Father.FirstName + " " + x.Father.LastName, FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                x.MotherId, MotherName = x.Mother == null ? "" : x.Mother.FirstName + " " + x.Mother.LastName, MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return [];
        return ParentRecipientResolver.Resolve(action.ToFather, action.ToMother,
                new ParentRecipientResolver.Parent(family.FatherId, family.FatherMobile), new ParentRecipientResolver.Parent(family.MotherId, family.MotherMobile))
            .Select(x =>
            {
                var isFather = x.PersonId == family.FatherId;
                return new Recipient(new PersonForSendSMS { Id = x.PersonId!.Value, Mobile = x.Mobile, FamilyTitle = subject.Family, TenantId = tenantId },
                    (isFather ? family.FatherName : family.MotherName).Trim(), isFather ? "پدر" : "مادر");
            }).ToList();
    }

    private async Task<List<Recipient>> StaffAsync(FlowAction action, FlowSubject subject, ProjectWorkKind? work, int tenantId, CancellationToken ct)
    {
        var ids = action.UserIds.ToHashSet();
        if (action.ToWorkers && subject.ProjectId is { } projectId)
            ids.UnionWith(await FlowSubject.WorkersAsync(uow, projectId, work, ct));
        List<byte> roles = [];
        if (action.ToManagers) roles.Add((byte)Domain.Enums.Roles.Admin);
        if (action.ToSecretaries) roles.Add((byte)Domain.Enums.Roles.Secretary);
        var users = await uow.Users.AsNoTracking()
            .Where(x => x.Active && (ids.Contains(x.Id) || uow.UserRoles.Any(r => r.UserId == x.Id && r.Active && roles.Contains(r.RoleId))))
            .OrderBy(x => x.Id).Select(x => new { x.Id, x.Mobile, Name = (x.FirstName + " " + x.LastName).Trim() }).ToListAsync(ct);
        return users.Where(x => x.Mobile.IsValidMobile()).DistinctBy(x => x.Mobile)
            .Select(x => new Recipient(new PersonForSendSMS { Id = x.Id, Mobile = x.Mobile, FamilyTitle = subject.Family, PersonTitle = x.Name, TenantId = tenantId }, x.Name, "پرسنل"))
            .ToList();
    }
}
