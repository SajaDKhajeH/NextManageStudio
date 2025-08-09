using Studio.Application.Features.Projects.Dtos;

namespace Studio.Application.Features.Projects.Queries.GetCheckList;

public class GetCheckListQuery : IRequest<List<ProjectCheckListDto>>
{
    public Guid? ProjectId { get; set; }
    public Guid? ProjectTypeId { get; set; }
}
