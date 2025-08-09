using Microsoft.Extensions.Localization;
using Studio.Application.Features.BasicInfo.Commands.Shared;

namespace Studio.Application.Features.Items.Commands.CreateItem;

public class CreateItemCommandValidator : ItemUpsertValidator<CreateItemCommand>
{
    public CreateItemCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}