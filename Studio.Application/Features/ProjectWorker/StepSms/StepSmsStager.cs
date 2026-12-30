using Studio.Application.Constants;
using Studio.Application.Features.ProjectReturns;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;

namespace Studio.Application.Features.ProjectWorker.StepSms;

/// <summary>
/// Keeps the SMS queue in step with a card that moved on a preparation board, in the save of the move itself (never sends or
/// saves). Leaving a step cancels its waiting SMS; a move forward queues the SMS of the step it enters; a move back queues
/// nothing. At most one SMS waits per project and step (also a unique index).
/// </summary>
public sealed class StepSmsStager(IStudioUnitOfWork uow)
{
    /// <param name="targetStepId">Null = the free projects of the board.</param>
    public async Task MovedAsync(Project project, CheckListCategories? category, long? targetStepId, bool forward, CancellationToken ct)
    {
        if (ProjectWorkKinds.Of(category) is not { } work)
            return;

        var key = StepSmsRules.TemplateKey(work);
        var boardTemplates = await uow.NotificationTemplates.AsNoTracking().Where(x => x.Key == key).Select(x => x.Id).ToListAsync(ct);
        var waiting = await uow.NotificationSchedules
            .Where(x => x.EntityName == nameof(Project) && x.EntityId == project.Id && x.StepId != null
                && x.TemplateId != null && boardTemplates.Contains(x.TemplateId.Value) && x.SentAt == null && !x.Canceled)
            .ToListAsync(ct);
        foreach (var row in waiting.Where(x => x.StepId != targetStepId))
        {
            row.SetCancel(SeedConstants.AdminId);
            row.CancelDesc = "پروژه پیش از زمان ارسال از این مرحله خارج شد";
        }

        if (!forward || targetStepId is not { } stepId || waiting.Any(x => x.StepId == stepId))
            return;

        var template = await uow.Items.AsNoTracking()
            .Where(x => x.Id == stepId && x.NotificationTemplateId != null)
            .Join(uow.NotificationTemplates, x => x.NotificationTemplateId, x => x.Id, (_, x) => new { x.Id, x.Key, x.Active, x.RepeatOnReentry })
            .FirstOrDefaultAsync(ct);
        if (template is not { Active: true } || template.Key != key
            || stepId == await StepSmsRules.FirstStepIdAsync(uow, project.TenantId, StepSmsRules.CategoryId(work), ct))
            return;

        if (!template.RepeatOnReentry && await uow.NotificationSchedules.AnyAsync(x => x.EntityName == nameof(Project)
                && x.EntityId == project.Id && x.StepId == stepId && x.SentAt != null, ct))
            return;

        uow.NotificationSchedules.Add(new NotificationSchedule(nameof(Project), project.Id,
            DateTime.Now.AddMinutes(StepSmsRules.DelayMinutes), template.Id)
        {
            TenantId = project.TenantId,
            OperationId = Guid.NewGuid(),
            StepId = stepId
        });
    }
}
