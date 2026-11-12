using FluentValidation;

namespace Studio.Application.Features.Projects.Commands.SaveCustomerReactions;

public class SaveCustomerReactionsCommandValidator : AbstractValidator<SaveCustomerReactionsCommand>
{
    public SaveCustomerReactionsCommandValidator()
    {
        RuleFor(x => x.ProjectId)
            .GreaterThan(0)
            .WithMessage("شناسه پروژه معتبر نیست");

        RuleFor(x => x)
            .Must(x => x.Approved.Any() || x.Rejected.Any())
            .WithMessage("لطفاً حداقل یک فایل را بررسی کنید");

        // SEC-P02: each file once, and never both approved and rejected.
        RuleFor(x => x)
            .Must(x => { var ids = (x.Approved ?? []).Concat((x.Rejected ?? []).Select(r => r.Id)).ToList(); return ids.Count == ids.Distinct().Count(); })
            .WithMessage("هر فایل فقط یک بار و فقط در یکی از دو فهرست تأیید یا رد قرار گیرد");

        RuleFor(x => x.OverallNote)
            .MaximumLength(1000)
            .WithMessage("توضیحات کلی نباید بیشتر از 1000 کاراکتر باشد");

        RuleForEach(x => x.Rejected)
            .ChildRules(rejected =>
            {
                rejected.RuleFor(r => r.Id)
                    .GreaterThan(0)
                    .WithMessage("شناسه فایل معتبر نیست");

                rejected.RuleFor(r => r.Reason)
                    .MaximumLength(500)
                    .WithMessage("دلیل رد نباید بیشتر از 500 کاراکتر باشد");
            });
    }
}
