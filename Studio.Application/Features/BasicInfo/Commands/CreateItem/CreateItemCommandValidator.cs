using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandValidator : BaseAbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Title)
            .Must(CheckTitleEmpty).WithMessage(localizer["TitleRequired"])
            .MaximumLength(100).WithMessage(localizer["TitleMaxLength"]);

        RuleFor(i => i.CategoryId)
            .NotEmpty().WithMessage(localizer["CategoryRequired"]);
    }
}