using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.BasicInfo.Commands.Shared;

public class ItemUpsertValidator<T> : BaseAbstractValidator<T> where T : IItemUpsert
{
    public ItemUpsertValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Title)
            .Must(CheckTitleEmpty)
            .WithMessage(localizer["TitleRequired"])
            .MaximumLength(100)
            .WithMessage(localizer["TitleMaxLength"]);

        RuleFor(i => i.CategoryId)
            .NotEmpty()
            .WithMessage(localizer["CategoryRequired"]);
    }
}
