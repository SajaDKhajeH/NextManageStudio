using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Queries.GetAllProjects;

public record GetAllProjectsQuery : IRequest<List<ItemComboBoxDto>>;