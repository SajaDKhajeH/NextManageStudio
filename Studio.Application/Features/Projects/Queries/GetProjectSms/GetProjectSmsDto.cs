namespace Studio.Application.Features.Projects.Queries.GetProjectSms;

/// <param name="IsManual">Typed by staff (no template, no scheduled row, not tied to an invoice or appointment); false = sent by the system.</param>
/// <param name="Status"><c>sent</c>, <c>failed</c>, <c>canceled</c> or <c>pending</c>.</param>
public sealed record GetProjectSmsDto(
    long Id,
    string Text,
    string Mobile,
    string Template,
    bool IsManual,
    string Creator,
    string Status,
    string RegisteredAt,
    string SentAt);
