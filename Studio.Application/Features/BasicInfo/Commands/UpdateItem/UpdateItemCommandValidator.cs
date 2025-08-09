using Microsoft.Extensions.Localization;
using Studio.Application.Features.BasicInfo.Commands.Shared;

namespace Studio.Application.Features.BasicInfo.Commands.UpdateItem;

public class UpdateItemCommandValidator : ItemUpsertValidator<UpdateItemCommand>
{
    public UpdateItemCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}
