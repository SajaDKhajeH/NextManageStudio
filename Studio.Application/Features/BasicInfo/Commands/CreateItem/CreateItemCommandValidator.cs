using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandValidator : AbstractValidator<CreateItemCommand>
{
    public CreateItemCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Title)
            .NotEmpty().WithMessage(localizer["TitleRequired"])
            .MaximumLength(100).WithMessage(localizer["TitleMaxLength"]);

        RuleFor(i => i.CategoryId)
            .NotEmpty().WithMessage(localizer["CategoryRequired"]);

        RuleFor(i => i.Priority)
            .GreaterThan((short)0).WithMessage(localizer["PriorityMustBeGreaterThanZero"]);
    }
}