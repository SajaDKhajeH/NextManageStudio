using FluentValidation;

namespace Studio.Application.Features.Tracks.Commands.CreateTrack;

public class CreateTrackCommandValidator : AbstractValidator<CreateTrackCommand>
{
    public CreateTrackCommandValidator()
    {
        RuleFor(x => x.familyId)
            .NotEmpty().WithMessage("شناسه خانواده ضروری است")
            .Must(BeParsableLong).WithMessage("شناسه خانواده معتبر نیست");
        RuleFor(x => x.caseType)
            .NotEmpty().WithMessage("نوع پیگیری ضروری است")
            .Must(BeParsableLong).WithMessage("نوع پیگیری معتبر نیست");
    }

    internal static bool BeParsableLong(string value)
        => long.TryParse(value, out var parsed) && parsed > 0;
}
