using FluentValidation;
using Microsoft.Extensions.Localization;
using Studio.Application.Helpers;

namespace Studio.Application.Features.UploadFiles.Commands;

public class UploadFileCommandValidator : AbstractValidator<UploadFileCommand>
{
    public UploadFileCommandValidator(IStringLocalizer<SharedResource> localizer)
    {
        RuleFor(p => p.Path).Must(ValidExtention).WithMessage("پسوند فایل نامعتبر است!");
    }
    private bool ValidExtention(string path)
    {
        return UploadFileHelper.GetFileTypeByName(path) == UploadFileHelper.FileTypes.Picture;
    }
}