using Studio.Application.Common.Abstractions;
using Studio.Application.Dtos;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.ProjectWorker.StepSms;

/// <summary>
/// Recipients and text of a step SMS queued by <see cref="StepSmsStager"/>, read when it is due. Shared by the SMS worker and
/// the queue preview so the two cannot disagree. Read-only; tenant filters are bypassed (the worker has no request
/// tenant), so every query carries an explicit tenant predicate.
/// </summary>
public static class StepSmsDelivery
{
    public sealed record Plan(long ProjectId, long TemplateId, string Text, IReadOnlyList<StepSmsPerson> Persons);

    public sealed record StepSmsPerson(PersonForSendSMS Person, string Name, bool IsFather);

    /// <returns>The plan, or the reason the row must be cancelled.</returns>
    public static async Task<(Plan Plan, string CancelReason)> ResolveAsync(IStudioUnitOfWork uow, NotificationSchedule row, CancellationToken ct)
    {
        var (tenantId, stepId) = (row.TenantId, row.StepId);
        var step = await uow.Items.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == stepId && x.TenantId == tenantId && !x.Deleted && x.Active)
            .Select(x => new { x.CategoryId, x.Title, x.NotificationTemplateId })
            .SingleOrDefaultAsync(ct);
        if (step == null || StepSmsRules.WorkOf(step.CategoryId) is not { } work)
            return (null, "این مرحله حذف یا غیرفعال شده است");
        if (stepId == await StepSmsRules.FirstStepIdAsync(uow, tenantId, step.CategoryId, ct))
            return (null, "برای مرحله اول پیامک ارسال نمی‌شود");

        // The step's settings as they are now, not as they were when the card moved.
        var template = await uow.NotificationTemplates.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == step.NotificationTemplateId && x.TenantId == tenantId && !x.Deleted)
            .Select(x => new { x.Id, x.Active, x.TemplateText, x.SendToFather, x.SendToMother })
            .SingleOrDefaultAsync(ct);
        if (template is not { Active: true })
            return (null, "پیامک این مرحله خاموش است");

        var project = await uow.Projects.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == row.EntityId && x.TenantId == tenantId)
            .Select(x => new { x.Id, x.Deleted, x.IsFailed, x.FamilyId, x.DesignerStepId, x.EditorStepId, x.AlbumDesignerStepId })
            .SingleOrDefaultAsync(ct);
        if (project == null || project.Deleted)
            return (null, "پروژه حذف شده است");
        if (project.IsFailed)
            return (null, "پروژه ناموفق بسته شده است");
        var current = work switch
        {
            ProjectWorkKind.Photo => project.DesignerStepId,
            ProjectWorkKind.Video => project.EditorStepId,
            _ => project.AlbumDesignerStepId
        };
        if (current != stepId)
            return (null, "پروژه دیگر در این مرحله نیست");

        var family = await uow.Families.IgnoreQueryFilters().AsNoTracking()
            .Where(x => x.Id == project.FamilyId && x.TenantId == tenantId && !x.Deleted)
            .Select(x => new
            {
                x.Title,
                x.FatherId,
                FatherName = x.Father == null ? "" : x.Father.FirstName + " " + x.Father.LastName,
                FatherMobile = x.Father == null ? "" : x.Father.Mobile,
                x.MotherId,
                MotherName = x.Mother == null ? "" : x.Mother.FirstName + " " + x.Mother.LastName,
                MotherMobile = x.Mother == null ? "" : x.Mother.Mobile
            }).SingleOrDefaultAsync(ct);
        if (family == null)
            return (null, "خانواده پروژه یافت نشد");

        var persons = ParentRecipientResolver.Resolve(template.SendToFather, template.SendToMother,
                new ParentRecipientResolver.Parent(family.FatherId, family.FatherMobile),
                new ParentRecipientResolver.Parent(family.MotherId, family.MotherMobile))
            .Select(x =>
            {
                var isFather = x.PersonId == family.FatherId;
                return new StepSmsPerson(
                    new PersonForSendSMS { Id = x.PersonId!.Value, Mobile = x.Mobile, FamilyTitle = family.Title, TenantId = tenantId },
                    (isFather ? family.FatherName : family.MotherName).Trim(), isFather);
            }).ToList();
        // Cancelled, not "sent": the step can still send once a number is recorded and the project comes back to it.
        if (persons.Count == 0)
            return (null, "شماره موبایل معتبری برای مشتری ثبت نشده است");

        return (new Plan(project.Id, template.Id, StepSmsRules.Text(template.TemplateText, family.Title, step.Title), persons), null);
    }
}
