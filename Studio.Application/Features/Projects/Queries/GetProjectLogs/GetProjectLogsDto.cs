namespace Studio.Application.Features.Projects.Queries.GetProjectLogs;

public sealed record GetProjectLogsDto(string Creator, string Type, string Text, string DateTime);