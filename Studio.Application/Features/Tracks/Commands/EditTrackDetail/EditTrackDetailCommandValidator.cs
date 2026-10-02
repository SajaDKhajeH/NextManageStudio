using FluentValidation;

namespace Studio.Application.Features.Tracks.Commands.EditTrackDetail;

public class EditTrackDetailCommandValidator : AbstractValidator<EditTrackDetailCommand>
{
    public EditTrackDetailCommandValidator()
    {
        RuleFor(x => x.trackId)
            .GreaterThan(0).WithMessage("شناسه پرونده معتبر نیست");
        RuleFor(x => x)
            .Must(x => x.detailId > 0 || x.trackDetailId > 0).WithMessage("شناسه سابقه پیگیری معتبر نیست");
        RuleFor(x => x.td_Desc)
            .NotEmpty().WithMessage("توضیحات پیگیری ضروری است")
            .MaximumLength(4000).WithMessage("توضیحات پیگیری نباید بیشتر از ۴۰۰۰ نویسه باشد");
        RuleFor(x => x.td_Date)
            .NotEmpty().WithMessage("تاریخ پیگیری ضروری است")
            .Must(TrackDetailValidationRules.IsValidShamsiDate).WithMessage("تاریخ پیگیری معتبر نیست");
        RuleFor(x => x.td_Time)
            .NotEmpty().WithMessage("ساعت پیگیری ضروری است")
            .Must(TrackDetailValidationRules.IsValidTime).WithMessage("ساعت پیگیری معتبر نیست");
        RuleFor(x => x)
            .Must(x => string.IsNullOrWhiteSpace(x.td_NextDate) == string.IsNullOrWhiteSpace(x.td_NextTime))
            .WithMessage("برای پیگیری بعدی، تاریخ و ساعت را با هم وارد کنید");
        RuleFor(x => x.td_NextDate)
            .Must(x => string.IsNullOrWhiteSpace(x) || TrackDetailValidationRules.IsValidShamsiDate(x))
            .WithMessage("تاریخ پیگیری بعدی معتبر نیست");
        RuleFor(x => x.td_NextTime)
            .Must(x => string.IsNullOrWhiteSpace(x) || TrackDetailValidationRules.IsValidTime(x))
            .WithMessage("ساعت پیگیری بعدی معتبر نیست");
        RuleFor(x => x.td_nextResponsible)
            .Must(TrackDetailValidationRules.IsOptionalParsableLong).WithMessage("مسئول پیگیری بعدی معتبر نیست");
        RuleFor(x => x)
            .Must(x => string.IsNullOrWhiteSpace(x.td_NextDate) || !string.IsNullOrWhiteSpace(x.td_nextResponsible))
            .WithMessage("مسئول پیگیری بعدی ضروری است");
    }
}
