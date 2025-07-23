using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandValidator : AbstractValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.ProjectTitle)
            .NotEmpty()
            .WithMessage(localizer["Title is required."])
            .MaximumLength(255)
            .WithMessage(localizer["TitleMaxLength"]);

        RuleFor(x => x.StartDate)
            .NotEmpty()
            .WithMessage(localizer["DateRequired"])
            .Must(x => new PersianDate(x).HasDate)
            .WithMessage(localizer["InvalidDate"]);

        RuleFor(x => x.EndDate)
            .NotEmpty()
            .WithMessage(localizer["DateRequired"])
            .Must(x => new PersianDate(x).HasDate)
            .WithMessage(localizer["InvalidDate"]);

        RuleFor(x => x.FamilyId)
          .NotEmpty()
          .WithMessage("family is required");

    }
}
