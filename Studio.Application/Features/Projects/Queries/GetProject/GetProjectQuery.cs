namespace Studio.Application.Features.Projects.Queries.GetProject;

public record GetProjectQuery(long Id) : IRequest<Result<GetProjectVM>>;