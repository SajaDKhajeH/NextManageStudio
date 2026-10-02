using FluentValidation;

namespace Studio.Application.Features.Tags.TagGroups.Commands.CreateTagGroup;

public class CreateTagGroupCommandValidator : AbstractValidator<CreateTagGroupCommand>
{
    public CreateTagGroupCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("عنوان گروه تگ الزامی است")
            .MaximumLength(255).WithMessage("عنوان گروه تگ نباید بیشتر از 255 کاراکتر باشد");

        RuleFor(x => x.Color)
            .MaximumLength(8).WithMessage("رنگ نباید بیشتر از 8 کاراکتر باشد");
    }
}
