using FluentValidation;

namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;

public class GetLoginAuditLogsQueryValidator : AbstractValidator<GetLoginAuditLogsQuery>
{
    public GetLoginAuditLogsQueryValidator()
    {
        RuleFor(x => x.To)
            .Must((q, to) => to > q.From)
            .When(x => x.From.HasValue && x.To.HasValue)
            .WithMessage("تاریخ پایان باید بعد از تاریخ شروع باشد");

        RuleFor(x => x.Method).IsInEnum();
        RuleFor(x => x.Outcome).IsInEnum();
        RuleFor(x => x.Category).IsInEnum();
        RuleFor(x => x.EventType).IsInEnum();
        RuleFor(x => x.PageIndex).GreaterThanOrEqualTo(0);
        RuleFor(x => x.PageSize).GreaterThan(0);
        RuleFor(x => x.SearchText).MaximumLength(100);
        RuleFor(x => x.IpAddress).MaximumLength(45);
    }
}
