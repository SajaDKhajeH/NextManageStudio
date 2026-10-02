using FluentValidation;

namespace Studio.Application.Features.Tracks.Commands.DeleteTrack;

public class DeleteTrackCommandValidator : AbstractValidator<DeleteTrackCommand>
{
    public DeleteTrackCommandValidator()
    {
        RuleFor(x => x.trackId)
            .GreaterThan(0).WithMessage("شناسه پرونده معتبر نیست");
    }
}
