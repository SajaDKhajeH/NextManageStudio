using Studio.Domain.Enums;
using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditLogs;

/// <summary>
/// Paged sign-in log of the current tenant, newest first. All filters are optional and combine with AND.
/// <see cref="PaginatedRequestBase.PageIndex"/> is 0-based; <see cref="PaginatedRequestBase.SearchText"/> matches the
/// attempted user name / mobile number and the IP address.
/// </summary>
public sealed class GetLoginAuditLogsQuery : PaginatedRequestBase, IRequest<Result<PaginatedResultDto<LoginAuditLogDto>>>
{
    /// <summary>Start of the period, inclusive. Send with an offset (e.g. <c>2026-11-01T00:00:00Z</c>).</summary>
    public DateTimeOffset? From { get; set; }
    /// <summary>End of the period, exclusive.</summary>
    public DateTimeOffset? To { get; set; }
    public LoginMethods? Method { get; set; }
    /// <summary>One specific outcome (ANDed with <see cref="Succeeded"/> when both are sent).</summary>
    public LoginOutcomes? Outcome { get; set; }
    /// <summary><c>true</c> = only successful sign-ins (token issued); <c>false</c> = only refused attempts.</summary>
    public bool? Succeeded { get; set; }
    /// <summary>Person id of a staff member / customer, to see one person's history.</summary>
    public long? UserId { get; set; }
    /// <summary>Exact IP address.</summary>
    public string IpAddress { get; set; }
    /// <summary>Default: sign-in attempts only, so a client that does not know security events never gets one.</summary>
    public LoginAuditCategory Category { get; set; }
    /// <summary>One security event; <see cref="Category"/> is then ignored.</summary>
    public SecurityEvents? EventType { get; set; }
}

public enum LoginAuditCategory
{
    SignIns = 0,
    Security = 1,
    All = 2
}
