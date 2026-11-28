using FluentValidation;
using Studio.Application.Features.Tracks.Commands;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Tracks.Queries.GetTrackManageGrid;

public class GetTrackManageGridQueryValidator : AbstractValidator<GetTrackManageGridQuery>
{
    public const int MaxPageSize = 200;

    public GetTrackManageGridQueryValidator()
    {
        RuleFor(x => x.PageIndex).GreaterThanOrEqualTo(0).WithMessage("شماره صفحه معتبر نیست");
        RuleFor(x => x.PageSize).InclusiveBetween(1, MaxPageSize).WithMessage($"تعداد نمایش باید بین ۱ تا {MaxPageSize} باشد");
        RuleFor(x => x.SearchText).MaximumLength(100).WithMessage("متن جستجو حداکثر ۱۰۰ کاراکتر است");

        RuleFor(x => x.NextFrom)
            .Must(TrackDetailValidationRules.IsValidShamsiDate).WithMessage("تاریخ شروع پیگیری بعدی صحیح نیست")
            .When(x => !string.IsNullOrWhiteSpace(x.NextFrom));
        RuleFor(x => x.NextTo)
            .Must(TrackDetailValidationRules.IsValidShamsiDate).WithMessage("تاریخ پایان پیگیری بعدی صحیح نیست")
            .When(x => !string.IsNullOrWhiteSpace(x.NextTo));
        RuleFor(x => x.NextTo)
            .Must((q, to) => q.NextFrom.ToMiladi().Date <= to.ToMiladi().Date)
            .WithMessage("تاریخ شروع نمی‌تواند بعد از تاریخ پایان باشد")
            .When(x => TrackDetailValidationRules.IsValidShamsiDate(x.NextFrom)
                       && TrackDetailValidationRules.IsValidShamsiDate(x.NextTo));
    }
}
