using FluentValidation;

namespace Studio.Application.Features.Tags.Tags.Commands.UpdateTag;

public class UpdateTagCommandValidator : AbstractValidator<UpdateTagCommand>
{
    public UpdateTagCommandValidator()
    {
        RuleFor(x => x.Id)
            .GreaterThan(0).WithMessage("شناسه تگ نامعتبر است");

        RuleFor(x => x.Title)
            .NotEmpty().WithMessage("عنوان تگ الزامی است")
            .MaximumLength(255).WithMessage("عنوان تگ نباید بیشتر از 255 کاراکتر باشد");

        RuleFor(x => x.GroupId)
            .GreaterThan(0).WithMessage("گروه تگ الزامی است");
    }
}
