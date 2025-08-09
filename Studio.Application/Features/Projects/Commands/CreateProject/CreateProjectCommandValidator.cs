using Microsoft.Extensions.Localization;
using Studio.Application.Features.Projects.Commands.Shared;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommandValidator : ProjectUpsertValidator<CreateProjectCommand>
{
    public CreateProjectCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}
