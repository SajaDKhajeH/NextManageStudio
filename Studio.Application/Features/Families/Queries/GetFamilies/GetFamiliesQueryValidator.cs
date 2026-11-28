using FluentValidation;

namespace Studio.Application.Features.Families.Queries.GetFamilies;

public class GetFamiliesQueryValidator : AbstractValidator<GetFamiliesQuery>
{
    public GetFamiliesQueryValidator()
    {
        RuleFor(x => x.MinInvoiceTotal).GreaterThanOrEqualTo(0).When(x => x.MinInvoiceTotal.HasValue)
            .WithMessage("حداقل مبلغ فاکتورها نمی‌تواند منفی باشد");
        RuleFor(x => x.MaxInvoiceTotal).GreaterThanOrEqualTo(0).When(x => x.MaxInvoiceTotal.HasValue)
            .WithMessage("حداکثر مبلغ فاکتورها نمی‌تواند منفی باشد");
        RuleFor(x => x.MaxInvoiceTotal)
            .Must((q, max) => q.MinInvoiceTotal <= max)
            .When(x => x.MinInvoiceTotal.HasValue && x.MaxInvoiceTotal.HasValue)
            .WithMessage("مبلغ شروع نباید از مبلغ پایان بیشتر باشد");
    }
}
