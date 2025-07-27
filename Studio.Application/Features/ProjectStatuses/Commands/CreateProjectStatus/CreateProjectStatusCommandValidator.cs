using FluentValidation;

namespace Studio.Application.Features.ProjectStatuses.Commands.CreateProjectStatus;

public class CreateProjectStatusCommandValidator : AbstractValidator<CreateProjectStatusCommand>
{
    public CreateProjectStatusCommandValidator()
    {
        RuleFor(p => p.Title).NotEmpty().MaximumLength(255);
        //RuleFor(p => p.Description).NotEmpty();
        RuleFor(p => p.Priority).NotEmpty();
    }
}
