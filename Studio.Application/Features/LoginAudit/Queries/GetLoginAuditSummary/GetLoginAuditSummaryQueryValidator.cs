using FluentValidation;

namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;

public class GetLoginAuditSummaryQueryValidator : AbstractValidator<GetLoginAuditSummaryQuery>
{
    public GetLoginAuditSummaryQueryValidator()
    {
        RuleFor(x => x.To)
            .Must((q, to) => to > q.From)
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithMessage("تاریخ پایان باید بعد از تاریخ شروع باشد");

        RuleFor(x => x.To)
            .Must((q, to) => to - q.From <= TimeSpan.FromDays(LoginAuditRules.MaxSummaryDays))
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithMessage($"بازه گزارش نمی‌تواند بیشتر از {LoginAuditRules.MaxSummaryDays} روز باشد");

        RuleFor(x => x.Method).IsInEnum();
    }
}
