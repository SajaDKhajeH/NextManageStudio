namespace Studio.Application.Features.ProjectStatuses.Queries.GetProjectStatus;

public record GetProjectStatusQuery(long Id) : IRequest<Result<GetProjectStatusDto>>;
