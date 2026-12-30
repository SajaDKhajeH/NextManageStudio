using FluentValidation;
using Studio.Application.Features.ProjectReturns;
using Studio.Domain.Entities;
using Studio.Domain.NotifyHelper;

namespace Studio.Application.Features.ProjectWorker.StepSms;

/// <summary>The SMS settings of one preparation step.</summary>
public sealed record GetStepSmsQuery(long StepId) : IRequest<Result<StepSmsDto>>;

public sealed class StepSmsDto
{
    public long StepId { get; set; }
    public string StepTitle { get; set; }
    /// <summary>عکس، فیلم یا آلبوم</summary>
    public string Work { get; set; }
    public bool Active { get; set; }
    public bool RepeatOnReentry { get; set; }
    public string Text { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
    public int DelayMinutes { get; set; }
    public string FamilyTitleKey { get; set; }
    public string StepTitleKey { get; set; }
}

public sealed class SaveStepSmsCommand : IRequest<Result>
{
    public long StepId { get; set; }
    public bool Active { get; set; }
    public bool RepeatOnReentry { get; set; }
    public string Text { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
}

public sealed class SaveStepSmsCommandValidator : AbstractValidator<SaveStepSmsCommand>
{
    public SaveStepSmsCommandValidator()
    {
        RuleFor(x => x.Text).NotEmpty().WithMessage("متن پیامک را بنویسید")
            .MaximumLength(1000).WithMessage("متن پیامک نباید بیشتر از ۱۰۰۰ نویسه باشد");
        RuleFor(x => x).Must(x => x.SendToFather || x.SendToMother).WithName("recipients")
            .WithMessage("مشخص کنید پیامک برای آقا، خانم یا هر دو ارسال شود");
    }
}

public sealed class StepSmsSettingsHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetStepSmsQuery, Result<StepSmsDto>>, IRequestHandler<SaveStepSmsCommand, Result>
{
    private const string FirstStepMessage = "مرحله اول پیامک ندارد؛ پروژه با انتخاب طراح یا تدوینگر در این مرحله قرار می‌گیرد و هنوز کار شروع نشده است";

    public async Task<Result<StepSmsDto>> Handle(GetStepSmsQuery request, CancellationToken ct)
    {
        var step = await StepAsync(request.StepId, ct);
        if (!step.Success)
            return Result<StepSmsDto>.Failed(step.ErrorType, step.Message);

        var work = StepSmsRules.WorkOf(step.Data.CategoryId)!.Value;
        var template = await uow.NotificationTemplates.AsNoTracking().FirstOrDefaultAsync(x => x.Id == step.Data.NotificationTemplateId, ct)
            ?? await BaseTemplateAsync(StepSmsRules.TemplateKey(work), ct);
        return Result<StepSmsDto>.Ok(new StepSmsDto
        {
            StepId = step.Data.Id,
            StepTitle = step.Data.Title,
            Work = ProjectWorkKinds.Title(work),
            Active = template.Active,
            RepeatOnReentry = template.RepeatOnReentry,
            Text = template.TemplateText,
            SendToFather = template.SendToFather,
            SendToMother = template.SendToMother,
            DelayMinutes = StepSmsRules.DelayMinutes,
            FamilyTitleKey = StepSmsRules.FamilyTitleKey,
            StepTitleKey = StepSmsRules.StepTitleKey
        });
    }

    public Task<Result> Handle(SaveStepSmsCommand request, CancellationToken ct) => uow.ExecuteInTransactionAsync<Result>(async tct =>
    {
        var found = await StepAsync(request.StepId, tct);
        if (!found.Success)
            return Result.Failed(found.ErrorType, found.Message);
        var step = found.Data;
        var key = StepSmsRules.TemplateKey(StepSmsRules.WorkOf(step.CategoryId)!.Value);

        var template = await uow.NotificationTemplates.FirstOrDefaultAsync(x => x.Id == step.NotificationTemplateId, tct);
        // Steps of older studios share the base template: a step gets one of its own before anything is written on it.
        if (template == null || template.IsBaseTemplate
            || await uow.Items.AnyAsync(x => x.Id != step.Id && x.NotificationTemplateId == template.Id, tct))
        {
            template = Domain.NotifyHelper.Notification.CloneTemplate(template ?? await BaseTemplateAsync(key, tct));
            template.Title = TitleOf(key, step.Title);
            uow.NotificationTemplates.Add(template);
            var added = await uow.SaveChangesAsync(tct);
            if (!added.Success)
                return added;
            step.NotificationTemplateId = template.Id;
        }

        template.Title = TitleOf(key, step.Title);
        template.Active = request.Active;
        template.RepeatOnReentry = request.RepeatOnReentry;
        template.TemplateText = request.Text.Trim();
        template.SendToFather = request.SendToFather;
        template.SendToMother = request.SendToMother;
        return await uow.SaveChangesAsync(tct);
    }, ct);

    /// <summary>A step that may have an SMS: of this studio, on a preparation board and not its first one.</summary>
    private async Task<Result<Item>> StepAsync(long id, CancellationToken ct)
    {
        var step = await uow.Items.FirstOrDefaultAsync(x => x.Id == id, ct);
        if (step == null || StepSmsRules.WorkOf(step.CategoryId) == null)
            return Result<Item>.NotFound("مرحله‌ای با این شناسه یافت نشد");
        return step.Id == await StepSmsRules.FirstStepIdAsync(uow, step.TenantId, step.CategoryId, ct)
            ? Result<Item>.Invalid(FirstStepMessage)
            : Result<Item>.Ok(step);
    }

    private Task<NotificationTemplate> BaseTemplateAsync(string key, CancellationToken ct)
        => uow.NotificationTemplates.AsNoTracking().Where(x => x.Key == key && x.IsBaseTemplate).OrderBy(x => x.Id).FirstAsync(ct);

    private static string TitleOf(string key, string stepTitle)
    {
        var title = $"{BoardTitle(key)}({stepTitle})";
        return title.Length > 255 ? title[..255] : title;
    }

    private static string BoardTitle(string key) => key switch
    {
        DesignerStepChange.DesignerStepChangeKey => DesignerStepChange.DesignerStepChangeTitle,
        EditorStepChange.EditorStepChangeKey => EditorStepChange.EditorStepChangeTitle,
        _ => AlbumStepChange.AlbumStepChangeTitle
    };
}
