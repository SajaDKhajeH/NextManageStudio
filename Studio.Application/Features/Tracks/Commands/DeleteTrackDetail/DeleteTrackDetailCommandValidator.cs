using FluentValidation;

namespace Studio.Application.Features.Tracks.Commands.DeleteTrackDetail;

public class DeleteTrackDetailCommandValidator : AbstractValidator<DeleteTrackDetailCommand>
{
    public DeleteTrackDetailCommandValidator()
    {
        RuleFor(x => x.detailId)
            .GreaterThan(0).WithMessage("شناسه سابقه پیگیری معتبر نیست");
    }
}
