using Studio.Application.Features.ProjectStatuses.Commands.CreateProjectStatus;

namespace Studio.Application.Features.ProjectStatuses.Commands.UpdateProjectStatus;

public class UpdateProjectStatusCommand : CreateProjectStatusCommand
{
    public long Id { get; set; }
}
