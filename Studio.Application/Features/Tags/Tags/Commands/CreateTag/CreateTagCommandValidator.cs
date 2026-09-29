using FluentValidation;

namespace Studio.Application.Features.Tags.Tags.Commands.CreateTag;

public class CreateTagCommandValidator : AbstractValidator<CreateTagCommand>
{
    public CreateTagCommandValidator()
    {
        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("عنوان تگ الزامی است")
            .MaximumLength(255).WithMessage("عنوان تگ نباید بیشتر از 255 کاراکتر باشد");

        RuleFor(x => x.GroupId)
            .GreaterThan(0).WithMessage("گروه تگ الزامی است");
    }
}
