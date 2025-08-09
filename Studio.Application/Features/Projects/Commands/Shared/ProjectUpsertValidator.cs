using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectUpsertValidator<T> : BaseAbstractValidator<T> where T : IProjectUpsert
{
    public ProjectUpsertValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.ProjectTitle)
            .Must(CheckTitleEmpty)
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

        RuleFor(x => x as IProjectUpsert)
            .Must(CheckProjectRangeDate)
            .WithMessage("بازه زمانی بین تاریخ شروع و پایان پروژه معتبر نیست");

    }
    private bool CheckProjectRangeDate(IProjectUpsert project)
    {
        var endDate = new PersianDate(project.EndDate).MiladiDate;
        var startDate = new PersianDate(project.StartDate).MiladiDate;

        if (endDate < startDate)
        {
            return false;
        }
        return true;
    }
}
