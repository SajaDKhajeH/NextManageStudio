using Studio.Application.Features.Projects.Commands.Shared;

namespace Studio.Application.Features.Projects.Commands.CreateProject;

public class CreateProjectCommand : IProjectUpsert, IRequest<Result<long>>
{
    public string ProjectCode { get; set; }
    public List<long> ProjectTypeIds { get; set; }
    public long? ScheduleId { get; set; }
    public long FamilyId { get; set; }
    public bool IsForce { get; set; }
    public List<ProjectTimeModel> ProjectTimes { get; set; }
    public List<long> TagIds { get; set; }
    public string Description { get; set; }
}
