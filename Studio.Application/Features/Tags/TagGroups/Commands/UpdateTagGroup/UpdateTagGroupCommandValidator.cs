using FluentValidation;

namespace Studio.Application.Features.Tags.TagGroups.Commands.UpdateTagGroup;

public class UpdateTagGroupCommandValidator : AbstractValidator<UpdateTagGroupCommand>
{
    public UpdateTagGroupCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("شناسه گروه تگ نامعتبر است");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("عنوان گروه تگ الزامی است")
            .MaximumLength(255).WithMessage("عنوان گروه تگ نباید بیشتر از 255 کاراکتر باشد");

        RuleFor(x => x.Color)
            .MaximumLength(8).WithMessage("رنگ نباید بیشتر از 8 کاراکتر باشد");
    }
}
