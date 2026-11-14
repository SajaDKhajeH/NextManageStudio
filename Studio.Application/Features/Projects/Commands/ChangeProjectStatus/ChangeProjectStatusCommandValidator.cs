using FluentValidation;

namespace Studio.Application.Features.Projects.Commands.ChangeProjectStatus;

/// <summary>APP-106: shape checks; the transition rules are on <c>Project.ChangeStatus</c>.</summary>
public class ChangeProjectStatusCommandValidator : AbstractValidator<ChangeProjectStatusCommand>
{
    public ChangeProjectStatusCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.StatusId).GreaterThan(0);
    }
}
