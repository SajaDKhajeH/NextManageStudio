using Studio.Domain.Enums;

namespace Studio.Application.Features.Projects.Queries.GetFiles;

public record GetFilesQuery(long ProjectId, ProjectFileTypes? ProjectFileType) : IRequest<Result<List<GetFilesDto>>>;