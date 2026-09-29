namespace Studio.Application.Features.Tags.Tags.Queries.GetTagsByProject;

public record GetTagsByProjectQuery(long ProjectId) : IRequest<List<ProjectTagDto>>;
