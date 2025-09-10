using FluentValidation;
using Microsoft.Extensions.Localization;

namespace Studio.Application.Features.ProjectWorker.Command.CreateWorkerDesc;

public class CreateWorkerDescCommandValidator : AbstractValidator<CreateWorkerDescCommand>
{
    public CreateWorkerDescCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(i => i.Desc)
            .NotEmpty()
            .WithMessage("لطفاً متن توضیحات را وارد کنید");
    }
}