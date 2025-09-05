using Studio.Application.Features.Projects.Dtos;

namespace Studio.Application.Features.Projects.Queries.GetCheckList;

public class GetCheckListQuery : IRequest<List<ProjectCheckListDto>>
{
    public long? ProjectId { get; set; }
    public long? ProjectTypeId { get; set; }
}
