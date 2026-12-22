using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Domain.ValueObjects;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectUpsertValidator<T> : BaseAbstractValidator<T> where T : IProjectUpsert
{
    public ProjectUpsertValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(x => x.ProjectCode)
            .NotEmpty()
            .WithMessage(localizer["Project code is required."])
            .MaximumLength(50)
            .Must(BeNumericOnly)
            .WithMessage("کد پروژه باید فقط شامل اعداد باشد")
            .Must(CheckProjectCode)
            .WithMessage("کد پروژه معتبر نیست!");

        RuleFor(x => x.FamilyId)
          .NotEmpty()
          .WithMessage("family is required");

        //RuleFor(x => x as IProjectUpsert)
        //    .Must(CheckContract)
        //    .WithMessage("لطفاً مطمئن شوید تاریخ قرارداد و شماره قرارداد را صحیح وارد کردید");

        RuleForEach(x => x.ProjectTimes).ChildRules(projectTime =>
        {
            projectTime.RuleFor(x => x.Date)
                .Must(date => new PersianDate(date).IsValidDate)
                .WithMessage("تاریخ معتبر نیست");

            projectTime.RuleFor(x => x.Time)
                .Must(time => TimeSpan.TryParse(time, out _))
                .WithMessage("ساعت معتبر نیست");

            projectTime.RuleFor(x => x.Location)
                .NotNull()
                .WithMessage("لوکیشن باید مشخص شود");

            projectTime.RuleFor(x => x.Location.Id)
                .GreaterThan(0)
                .When(x => x.Location != null)
                .WithMessage("لوکیشن معتبر نیست");

            projectTime.RuleFor(x => x.Hall)
                .NotNull()
                .WithMessage("سالن باید مشخص شود");

            projectTime.RuleFor(x => x.Hall.Id)
                .GreaterThan(0)
                .When(x => x.Hall != null)
                .WithMessage("سالن معتبر نیست");

            projectTime.RuleForEach(x => x.Videos).ChildRules(video =>
            {
                video.RuleFor(x => x.Editor)
                    .NotNull()
                    .WithMessage("تدوینگر باید مشخص شود");

                video.RuleFor(x => x.Editor.Id)
                    .GreaterThan(0)
                    .When(x => x.Editor != null)
                    .WithMessage("تدوینگر معتبر نیست");
            });

        });

    }


    //private bool CheckContract(IProjectUpsert upsert)
    //{
    //    if (!upsert.HasContract)
    //        return true;

    //    if (string.IsNullOrEmpty(upsert.ContractNumber))
    //        return false;

    //    if (string.IsNullOrEmpty(upsert.ContractDate))
    //        return false;

    //    var date = new PersianDate(upsert.ContractDate);
    //    if (!date.HasDate || !date.IsValidDate)
    //        return false;

    //    return true;

    //}

    private bool CheckProjectCode(string projectCode)
    {
        return long.TryParse(projectCode, out _);
    }
    private bool BeNumericOnly(string code)
    {
        if (string.IsNullOrEmpty(code))
            return true;
        return code.All(char.IsDigit);
    }

    //private bool ValidateFilesWorker(List<ProjectFileItemModel> files)
    //{
    //    if (files == null)
    //        return true;
    //    if (!files.Any())
    //        return true;
    //    if (files.Any(x => (x.Worker?.Id ?? 0) <= 0))
    //    {
    //        return false;
    //    }

    //    return true;
    //}
}
