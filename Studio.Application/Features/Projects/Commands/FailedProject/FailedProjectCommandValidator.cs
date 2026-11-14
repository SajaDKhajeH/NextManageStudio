using FluentValidation;

namespace Studio.Application.Features.Projects.Commands.FailedProject;

/// <summary>APP-106: shape checks; the business rules are on <c>Project.MarkFailed</c>/<c>ReopenFromFailed</c>.</summary>
public class FailedProjectCommandValidator : AbstractValidator<FailedProjectCommand>
{
    public FailedProjectCommandValidator()
    {
        RuleFor(x => x.Id).GreaterThan(0);
        RuleFor(x => x.FailedReasonId).GreaterThan(0).When(x => x.FailedReasonId.HasValue);
        RuleFor(x => x.Desc).MaximumLength(2000);
    }
}
