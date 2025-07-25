using Studio.Application.Features.Projects.Commands.CreateProject;

namespace Studio.Application.Features.Projects.Queries.GetProject;

public record GetProjectQuery(Guid Id) : IRequest<Result<CreateProjectCommand>>;