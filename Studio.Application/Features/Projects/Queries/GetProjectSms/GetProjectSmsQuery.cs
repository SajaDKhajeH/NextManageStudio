namespace Studio.Application.Features.Projects.Queries.GetProjectSms;

public sealed record GetProjectSmsQuery(long ProjectId) : IRequest<List<GetProjectSmsDto>>;
