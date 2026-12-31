using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Alerts;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Alerts.Commands;

/// <summary>POST /Alert/SaveRule. <c>Id == null</c> creates, otherwise updates (the condition can never change).</summary>
public sealed class SaveRuleCommand : AlertRuleDto, IRequest<Result<AlertRuleDto>>;

public sealed class SaveRuleCommandHandler(
    IStudioUnitOfWork uow, IAlertStore store, IAlertAccess access, ICurrentTenantService tenant, IAlertEvaluationSignal signal)
    : IRequestHandler<SaveRuleCommand, Result<AlertRuleDto>>
{
    public async Task<Result<AlertRuleDto>> Handle(SaveRuleCommand request, CancellationToken ct)
    {
        var viewer = await access.GetViewerAsync(ct);
        if (viewer is null || !viewer.CanManage)
            return Result<AlertRuleDto>.Failed(ErrorType.Forbidden, "شما اجازه مدیریت قوانین هشدار را ندارید");

        var isNew = request.Id is null;
        var scope = new AlertScope
        {
            StageIds = Norm(request.StageIds),
            StatusIds = Norm(request.StatusIds),
            ProjectTypeIds = Norm(request.ProjectTypeIds),
            TrackTypeIds = Norm(request.TrackTypeIds),
            TrackStatusIds = Norm(request.TrackStatusIds),
        };
        var input = new AlertRuleRules.Input(request.Title, request.Condition, request.Category, request.ThresholdHours,
            request.MinDebtAmount, scope, request.Priority, request.Recipients ?? [], request.ReminderHours,
            request.EscalateHours, request.CriticalHours, request.Enabled);
        var error = AlertRuleRules.Validate(input, isNew);
        if (error != null)
            return Invalid(error);

        var result = await uow.ExecuteInTransactionAsync(async token =>
        {
            // The overlap check is check-then-act: serialize rule edits of the tenant.
            await uow.AcquireExclusiveLockAsync(AlertLocks.For(tenant.CurrentTenant.TenantId), token);

            var rules = await store.GetRulesAsync(token);
            AlertRule rule;
            string oldFingerprint = null;
            if (isNew)
            {
                rule = new AlertRule { Condition = request.Condition, CreatedAtUtc = DateTime.UtcNow, CreatedById = viewer.UserId };
            }
            else
            {
                rule = rules.FirstOrDefault(x => x.Id == request.Id);
                if (rule is null)
                    return Result<AlertRuleDto>.Failed(ErrorType.NotFound, "قانون یافت نشد");
                if (rule.Condition != request.Condition)
                    return Invalid("شرط یک قانون موجود قابل تغییر نیست؛ قانون جدید بسازید");
                if (string.IsNullOrEmpty(request.Version) || !store.TrySetExpectedVersion(rule, request.Version))
                    return Result<AlertRuleDto>.Failed(ErrorType.Conflict, "نسخه قانون معتبر نیست؛ صفحه را بارگذاری مجدد کنید");
                oldFingerprint = AlertRuleRules.Fingerprint(rule, AlertScope.From(rule.Scopes));
            }

            var idError = await CheckScopeIdsAsync(rule, scope, token);
            if (idError != null)
                return Invalid(idError);

            rule.Title = request.Title.Trim();
            rule.Category = AlertCatalog.Find(request.Condition).Category;
            rule.ThresholdHours = request.ThresholdHours;
            rule.MinDebtAmount = request.MinDebtAmount;
            AlertCatalog.TryParsePriority(request.Priority, out var priority);
            rule.Priority = priority;
            rule.Recipients = AlertRuleRules.ParseRecipients(request.Recipients);
            rule.ReminderHours = request.ReminderHours;
            rule.EscalateHours = request.EscalateHours;
            rule.CriticalHours = request.CriticalHours;
            rule.Sms = request.Sms;
            rule.Enabled = request.Enabled;
            rule.UpdatedAtUtc = DateTime.UtcNow;
            rule.UpdatedById = viewer.UserId;
            ApplyScope(rule, scope);

            var conflict = AlertRuleRules.FindConflict(rule, scope, rules);
            if (conflict != null)
                return Result<AlertRuleDto>.Failed(ErrorType.Conflict,
                    $"این قانون با قانون «{conflict.Title}» هم‌پوشانی دارد؛ دامنه یکی از آن‌ها را مشخص‌تر یا جدا کنید");

            if (isNew)
                store.AddRule(rule);

            var now = DateTime.UtcNow;
            // A rule that was switched off, or whose evidence definition changed, no longer owns its active alerts: they are
            // cancelled (never "resolved") and the history is kept. The next evaluation recreates what still applies.
            var fingerprintChanged = oldFingerprint != null && oldFingerprint != AlertRuleRules.Fingerprint(rule, scope);
            if (!isNew && (!rule.Enabled || fingerprintChanged))
                await store.CancelActiveAsync(rule.Id, null,
                    rule.Enabled ? "قانون تغییر کرد" : "قانون غیرفعال شد", now, viewer.UserId, token);

            var save = await uow.SaveChangesAsync(token);
            if (!save.Success)
                return Result<AlertRuleDto>.Failed(save.ErrorType, save.Message);

            store.AddEvent(new AlertEvent
            {
                RuleId = rule.Id, AtUtc = now, Type = AlertEventType.RuleChanged, ActorUserId = viewer.UserId,
                Text = Truncate(isNew ? $"ایجاد قانون «{rule.Title}»" : $"ویرایش قانون «{rule.Title}»"),
            });
            save = await uow.SaveChangesAsync(token);
            if (!save.Success)
                return Result<AlertRuleDto>.Failed(save.ErrorType, save.Message);

            return Result<AlertRuleDto>.Ok(AlertMapper.ToDto(rule, store));
        }, ct);
        if (result.Success)
            signal.MarkDirty(tenant.CurrentTenant.TenantId);
        return result;
    }

    private static Result<AlertRuleDto> Invalid(string message)
        => new() { Success = false, Message = message, ErrorType = ErrorType.Validation, NoSideEffects = true };

    private static string Truncate(string text) => text.Length <= AlertEvent.TextMaxLength ? text : text[..AlertEvent.TextMaxLength];

    private static long[] Norm(IEnumerable<long> ids) => (ids ?? []).Distinct().OrderBy(x => x).ToArray();

    /// <summary>IDs must exist in the tenant's own lookups — or already be on this rule (removed ids stay until the manager fixes them).</summary>
    private async Task<string> CheckScopeIdsAsync(AlertRule rule, AlertScope scope, CancellationToken ct)
    {
        var current = AlertScope.From(rule.Scopes);
        var lookups = await store.GetLookupsAsync(ct);
        var info = AlertCatalog.Find(rule.Condition);

        // «Ready» may be a step of any of the three boards; the conditions of one board take that board's steps only.
        var stagePool = info.Category == AlertCategory.Project
            ? lookups.Stages.Values.SelectMany(x => x)
            : lookups.Stages.TryGetValue(AlertCatalog.CategoryName(info.Category), out var stages) ? stages : [];
        var pools = new Dictionary<AlertScopeKind, HashSet<long>>
        {
            [AlertScopeKind.Stage] = stagePool.Select(x => x.Id).ToHashSet(),
            [AlertScopeKind.ProjectStatus] = lookups.Statuses.Select(x => x.Id).ToHashSet(),
            [AlertScopeKind.ProjectType] = lookups.ProjectTypes.Select(x => x.Id).ToHashSet(),
            [AlertScopeKind.TrackType] = lookups.TrackTypes.Select(x => x.Id).ToHashSet(),
            [AlertScopeKind.TrackStatus] = lookups.TrackStatuses.Select(x => x.Id).ToHashSet(),
        };
        foreach (var kind in AlertRuleRules.ScopeKinds)
        {
            var existing = current.Of(kind);
            if (scope.Of(kind).Any(id => !pools[kind].Contains(id) && !existing.Contains(id)))
                return "یکی از موارد انتخاب‌شده در فیلترها برای این استودیو معتبر نیست";
        }
        return null;
    }

    private static void ApplyScope(AlertRule rule, AlertScope scope)
    {
        var wanted = AlertRuleRules.ScopeKinds
            .SelectMany(k => scope.Of(k).Select(id => (Kind: k, Id: id))).ToHashSet();
        foreach (var row in rule.Scopes.Where(r => !wanted.Contains((r.Kind, r.ValueId))).ToList())
            rule.Scopes.Remove(row);
        var have = rule.Scopes.Select(r => (r.Kind, r.ValueId)).ToHashSet();
        foreach (var (kind, id) in wanted.Where(w => !have.Contains((w.Kind, w.Id))))
            rule.Scopes.Add(new AlertRuleScope { Kind = kind, ValueId = id });
    }
}
