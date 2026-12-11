namespace Studio.Application.Features.Projects.Queries.GetProjectSms;

/// <param name="Status"><c>sent</c>, <c>failed</c>, <c>canceled</c> or <c>pending</c>.</param>
public sealed record GetProjectSmsDto(
    long Id,
    string Text,
    string Mobile,
    string Template,
    string Creator,
    string Status,
    string RegisteredAt,
    string SentAt);
