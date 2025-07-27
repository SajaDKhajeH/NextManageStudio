using FluentValidation;

namespace Studio.Application.Features.ProjectStatuses.Commands.UpdateProjectStatus;

public class UpdateProjectStatusCommandValidator : AbstractValidator<UpdateProjectStatusCommand>
{
    public UpdateProjectStatusCommandValidator()
    {
        RuleFor(p => p.Title).NotEmpty().MaximumLength(255);
        //RuleFor(p => p.Description).NotEmpty();
        RuleFor(p => p.Priority).NotEmpty();
    }
}
