using Microsoft.Extensions.Localization;
using Studio.Application.Features.Projects.Commands.Shared;

namespace Studio.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommandValidator : ProjectUpsertValidator<UpdateProjectCommand>
{
    public UpdateProjectCommandValidator(IStringLocalizer<SharedResource> localizer) : base(localizer)
    {
    }
}
