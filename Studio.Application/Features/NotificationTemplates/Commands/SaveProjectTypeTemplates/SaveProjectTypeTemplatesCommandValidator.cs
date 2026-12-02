using FluentValidation;

namespace Studio.Application.Features.NotificationTemplates.Commands.SaveProjectTypeTemplates;

public class SaveProjectTypeTemplatesCommandValidator : AbstractValidator<SaveProjectTypeTemplatesCommand>
{
    public const int MaxTextLength = 4000;
    public const int MaxReminderHours = 720;

    public SaveProjectTypeTemplatesCommandValidator()
    {
        RuleFor(x => x.ProjectTypeId).GreaterThan(0).WithMessage("نوع پروژه مشخص نشده است.");

        RuleFor(x => x.Templates)
            .NotEmpty().WithMessage("هیچ پیامکی برای ذخیره ارسال نشده است.")
            .Must(t => t.Select(x => x.Key).Distinct().Count() == t.Count)
            .WithMessage("هر پیامک فقط یک بار می‌تواند ارسال شود.");

        RuleForEach(x => x.Templates).ChildRules(template =>
        {
            template.RuleFor(t => t.Key)
                .Must(PerProjectTypeTemplateKeys.Contains)
                .WithMessage(t => $"پیامک «{t.Key}» برای شخصی‌سازی بر اساس نوع پروژه مجاز نیست.");

            template.RuleFor(t => t.Text)
                .MaximumLength(MaxTextLength)
                .WithMessage($"متن پیامک نباید بیشتر از {MaxTextLength} کاراکتر باشد.");

            template.RuleFor(t => t.SendHoursToEvent)
                .InclusiveBetween(0, MaxReminderHours)
                .When(t => t.SendHoursToEvent.HasValue)
                .WithMessage($"فاصله ارسال یادآوری باید بین ۰ تا {MaxReminderHours} ساعت باشد.");

            template.When(t => t.Active, () =>
            {
                template.RuleFor(t => t.Text)
                    .NotEmpty().WithMessage("متن پیامک فعال نمی‌تواند خالی باشد.");
                template.RuleFor(t => t)
                    .Must(t => t.SendToMother || t.SendToFather)
                    .WithName("Recipients")
                    .WithMessage("برای پیامک فعال حداقل یک گیرنده انتخاب کنید.");
            });
        });
    }
}
