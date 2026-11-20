using FluentValidation;
using Studio.Domain.Entities.Surveys;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Surveys.Rules;

public class SurveyRuleDto
{
    public long Id { get; set; }
    public string Name { get; set; }
    public SurveyEvent Event { get; set; }
    public long TemplateId { get; set; }
    public string TemplateName { get; set; }
    public int? TemplatePublishedVersion { get; set; }
    public int DelayHours { get; set; }
    public SurveyReceiver Receiver { get; set; }
    public SurveySendMode Mode { get; set; }
    public bool IsActive { get; set; }
}

public record GetSurveyRulesQuery : IRequest<List<SurveyRuleDto>>;

public class GetSurveyRulesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetSurveyRulesQuery, List<SurveyRuleDto>>
{
    public async Task<List<SurveyRuleDto>> Handle(GetSurveyRulesQuery request, CancellationToken ct)
        => await uow.SurveyRules.AsNoTracking()
            .OrderBy(x => x.Id)
            .Select(x => new SurveyRuleDto
            {
                Id = x.Id,
                Name = x.Name,
                Event = x.Event,
                TemplateId = x.TemplateId,
                TemplateName = x.Template.Name,
                TemplatePublishedVersion = (int?)x.Template.PublishedVersion.Number,
                DelayHours = x.DelayHours,
                Receiver = x.Receiver,
                Mode = x.Mode,
                IsActive = x.IsActive
            }).ToListAsync(ct);
}

public class SaveSurveyRuleCommand : IRequest<Result<long>>
{
    /// <summary>Null/0 creates a new rule.</summary>
    public long? Id { get; set; }
    public string Name { get; set; }
    public SurveyEvent Event { get; set; }
    public long TemplateId { get; set; }
    public int DelayHours { get; set; }
    public SurveyReceiver Receiver { get; set; }
    public SurveySendMode Mode { get; set; }
    public bool IsActive { get; set; }
}

public class SaveSurveyRuleCommandValidator : AbstractValidator<SaveSurveyRuleCommand>
{
    public SaveSurveyRuleCommandValidator()
    {
        RuleFor(x => x.Name).NotEmpty().WithMessage("عنوان قانون الزامی است")
            .MaximumLength(100).WithMessage("عنوان قانون نباید بیشتر از 100 کاراکتر باشد");
        RuleFor(x => x.Event).IsInEnum();
        RuleFor(x => x.Receiver).IsInEnum();
        RuleFor(x => x.Mode).IsInEnum();
        RuleFor(x => x.TemplateId).GreaterThan(0).WithMessage("پرسشنامه الزامی است");
        RuleFor(x => x.DelayHours).InclusiveBetween(0, 720).WithMessage("تاخیر مجاز بین صفر تا ۷۲۰ ساعت است");
    }
}

public class SaveSurveyRuleCommandHandler(IStudioUnitOfWork uow)
    : IRequestHandler<SaveSurveyRuleCommand, Result<long>>
{
    public async Task<Result<long>> Handle(SaveSurveyRuleCommand request, CancellationToken ct)
    {
        var template = await uow.SurveyTemplates.AsNoTracking()
            .Where(x => x.Id == request.TemplateId)
            .Select(x => new { x.IsActive, x.PublishedVersionId })
            .FirstOrDefaultAsync(ct);
        if (template is null)
            return Result<long>.NotFound("پرسشنامه یافت نشد");

        // An active rule must point at a questionnaire customers can actually receive.
        if (request.IsActive && (!template.IsActive || template.PublishedVersionId is null))
            return Result<long>.Invalid("برای قانون فعال، پرسشنامه باید منتشر و فعال باشد");

        SurveyRule rule;
        if (request.Id is long id and > 0)
        {
            rule = await uow.SurveyRules.FirstOrDefaultAsync(x => x.Id == id, ct);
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
        rule.TemplateId = request.TemplateId;
        rule.DelayHours = request.DelayHours;
        rule.Receiver = request.Receiver;
        rule.Mode = request.Mode;
        rule.IsActive = request.IsActive;

        var res = await uow.SaveChangesAsync(ct);
        return res.Success ? Result<long>.Ok(rule.Id) : res.Failed<long>();
    }
}
