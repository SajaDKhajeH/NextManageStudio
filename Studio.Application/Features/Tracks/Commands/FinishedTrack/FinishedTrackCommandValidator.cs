using FluentValidation;

namespace Studio.Application.Features.Tracks.Commands.FinishedTrack;

public class FinishedTrackCommandValidator : AbstractValidator<FinishedTrackCommand>
{
    public FinishedTrackCommandValidator()
    {
        RuleFor(x => x.trackId)
            .GreaterThan(0).WithMessage("شناسه پرونده معتبر نیست");
        RuleFor(x => x.reson)
            .Must(x => string.IsNullOrWhiteSpace(x) || long.TryParse(x, out var id) && id > 0)
            .WithMessage("علت عدم موفقیت معتبر نیست");
        RuleFor(x => x)
            .Must(x => x.success || !string.IsNullOrWhiteSpace(x.reson))
            .WithMessage("علت عدم موفقیت برای بستن ناموفق پرونده ضروری است");
    }
}
