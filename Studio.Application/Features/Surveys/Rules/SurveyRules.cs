using FluentValidation;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Rules;

public class SurveyRuleDto
{
    public long Id { get; set; }
    public string Name { get; set; }
    public SurveyEvent Event { get; set; }
    public long? ProjectStatusId { get; set; }
    public List<long> ProjectTypeIds { get; set; } = [];
    public long TemplateId { get; set; }
    public string TemplateName { get; set; }
    public int? TemplatePublishedVersion { get; set; }
    public int DelayHours { get; set; }
    public SurveyReceiver Receiver { get; set; }
    public SurveySendMode Mode { get; set; }
    public bool IsActive { get; set; }
    public bool Reminder { get; set; } = true;
}

public record GetSurveyRulesQuery : IRequest<List<SurveyRuleDto>>;

public class GetSurveyRulesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetSurveyRulesQuery, List<SurveyRuleDto>>
{
    public async Task<List<SurveyRuleDto>> Handle(GetSurveyRulesQuery request, CancellationToken ct)
    {
        var rows = await uow.SurveyRules.AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SurveyRuleDto
            {
                Id = x.Id,
                Name = x.Name,
                Event = x.Event,
                ProjectStatusId = x.ProjectStatusId,
                ProjectTypeIds = x.ProjectTypes.Select(t => t.ProjectTypeId).ToList(),
                TemplateId = x.TemplateId,
                TemplateName = x.Template.Name,
                TemplatePublishedVersion = (int?)x.Template.PublishedVersion.Number,
                DelayHours = x.DelayHours,
                Receiver = x.Receiver,
                Mode = x.Mode,
                IsActive = x.IsActive,
                Reminder = x.Reminder
            }).ToListAsync(ct);
        return rows;
    }
}

public class SaveSurveyRuleCommand : IRequest<Result<long>>
{
    /// <summary>Null/0 creates a new rule.</summary>
    [System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)]
    public long? Id { get; set; }
    public string Name { get; set; }
    public SurveyEvent Event { get; set; }
    [System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)]
    public long? ProjectStatusId { get; set; }
    /// <summary>Empty = every project type.</summary>
    [System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)]
    public List<long> ProjectTypeIds { get; set; } = [];
    [System.Text.Json.Serialization.JsonNumberHandling(System.Text.Json.Serialization.JsonNumberHandling.AllowReadingFromString)]
    public long TemplateId { get; set; }
    public int DelayHours { get; set; }
    public SurveyReceiver Receiver { get; set; }
    public SurveySendMode Mode { get; set; }
    public bool IsActive { get; set; }
    public bool Reminder { get; set; } = true;
}

public class SaveSurveyRuleCommandValidator : AbstractValidator<SaveSurveyRuleCommand>
{
    public SaveSurveyRuleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("عنوان قانون الزامی است")
            .MaximumLength(100).WithMessage("عنوان قانون نباید بیشتر از 100 کاراکتر باشد");
        RuleFor(x => x.Event).Equal(SurveyEvent.ProjectStatusChanged).WithMessage("رویداد قانون باید تغییر وضعیت پروژه باشد");
        RuleFor(x => x.ProjectStatusId).NotNull().GreaterThan(0).WithMessage("وضعیت پروژه الزامی است");
        RuleFor(x => x.ProjectTypeIds).NotNull().Must(l => l is null || l.All(i => i > 0)).WithMessage("نوع پروژه نامعتبر است");
        RuleFor(x => x.Receiver).IsInEnum();
        RuleFor(x => x.Mode).IsInEnum();
        RuleFor(x => x.TemplateId).GreaterThan(0).WithMessage("پرسشنامه الزامی است");
        RuleFor(x => x.DelayHours).InclusiveBetween(0, 720).WithMessage("تاخیر مجاز بین صفر تا ۷۲۰ ساعت است");
    }
}

public class SaveSurveyRuleCommandHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<SaveSurveyRuleCommand, Result<long>>
{
    // The overlap check and the write run under one per-tenant lock, so two simultaneous saves cannot both pass it.
    public Task<Result<long>> Handle(SaveSurveyRuleCommand request, CancellationToken ct)
        => uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"survey-rule-save:{tenantService.CurrentTenant.TenantId}", tct);
            return await SaveAsync(request, tct);
        }, ct);

    private async Task<Result<long>> SaveAsync(SaveSurveyRuleCommand request, CancellationToken ct)
    {
        var template = await uow.SurveyTemplates.AsNoTracking()
            .Where(x => x.Id == request.TemplateId)
            .Select(x => new { x.IsActive, x.PublishedVersionId, x.ProjectStatusId })
            .FirstOrDefaultAsync(ct);
        if (template is null)
            return Result<long>.NotFound("پرسشنامه یافت نشد");

        // An active rule must point at a questionnaire customers can actually receive.
        if (request.IsActive && (!template.IsActive || template.PublishedVersionId is null))
            return Result<long>.Invalid("برای قانون فعال، پرسشنامه باید منتشر و فعال باشد");

        // A rule references a published template of the very same status.
        if (template.ProjectStatusId != request.ProjectStatusId)
            return Result<long>.Invalid("وضعیت قانون باید با وضعیت پرسشنامه یکسان باشد");

        var typeIds = (request.ProjectTypeIds ?? []).Distinct().ToList();
        if (typeIds.Count > 0)
        {
            var found = await uow.Items.AsNoTracking().CountAsync(i => typeIds.Contains(i.Id), ct);
            if (found != typeIds.Count)
                return Result<long>.Invalid("نوع پروژه نامعتبر است");
        }

        // Reject overlapping active rules for the same status/type (an empty set means "all types").
        if (request.IsActive)
        {
            var currentId = request.Id ?? 0;
            var others = await uow.SurveyRules.AsNoTracking()
                .Where(r => r.IsActive && r.Id != currentId && r.ProjectStatusId == request.ProjectStatusId)
                .Select(r => new { r.Name, Types = r.ProjectTypes.Select(t => t.ProjectTypeId).ToList() })
                .ToListAsync(ct);
            var clash = others.FirstOrDefault(o => typeIds.Count == 0 || o.Types.Count == 0 || o.Types.Intersect(typeIds).Any());
            if (clash is not null)
                return Result<long>.Conflict($"قانون فعال «{clash.Name}» برای همین وضعیت و نوع پروژه وجود دارد");
        }

        SurveyRule rule;
        if (request.Id is long id and > 0)
        {
            rule = await uow.SurveyRules.Include(x => x.ProjectTypes).FirstOrDefaultAsync(x => x.Id == id, ct);
            if (rule is null)
                return Result<long>.NotFound("قانون یافت نشد");
        }
        else
        {
            rule = new SurveyRule();
            uow.SurveyRules.Add(rule);
        }

        rule.Name = request.Name.Trim();
        rule.Event = request.Event;
        rule.ProjectStatusId = request.ProjectStatusId;
        foreach (var old in rule.ProjectTypes.Where(t => !typeIds.Contains(t.ProjectTypeId)).ToList())
        {
            rule.ProjectTypes.Remove(old);
            uow.SurveyRuleProjectTypes.Remove(old);
        }
        foreach (var tid in typeIds.Where(t => rule.ProjectTypes.All(e => e.ProjectTypeId != t)))
            rule.ProjectTypes.Add(new SurveyRuleProjectType { ProjectTypeId = tid });
        rule.TemplateId = request.TemplateId;
        rule.DelayHours = request.DelayHours;
        rule.Receiver = request.Receiver;
        rule.Mode = request.Mode;
        rule.IsActive = request.IsActive;
        rule.Reminder = request.Reminder;

        var res = await uow.SaveChangesAsync(ct);
        return res.Success ? Result<long>.Ok(rule.Id) : res.Failed<long>();
    }
}
