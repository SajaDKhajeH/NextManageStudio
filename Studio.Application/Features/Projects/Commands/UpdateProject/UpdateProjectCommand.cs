using Studio.Application.Features.Projects.Commands.CreateProject;

namespace Studio.Application.Features.Projects.Commands.UpdateProject;

public class UpdateProjectCommand : CreateProjectCommand
{
    public Guid Id { get; set; }
}
