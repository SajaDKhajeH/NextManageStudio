using Studio.Domain.Enums;

namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;

/// <summary>
/// Aggregated sign-in statistics for a period. Defaults to the last <see cref="LoginAuditRules.DefaultSummaryDays"/> days;
/// the period may not exceed <see cref="LoginAuditRules.MaxSummaryDays"/> days. Day buckets are UTC days.
/// </summary>
public sealed class GetLoginAuditSummaryQuery : IRequest<Result<LoginAuditSummaryDto>>
{
    /// <summary>Start of the period, inclusive. Default: <see cref="To"/> minus 30 days.</summary>
    public DateTimeOffset? From { get; set; }
    /// <summary>End of the period, exclusive. Default: now.</summary>
    public DateTimeOffset? To { get; set; }
    /// <summary>Restrict to staff (Password) or customer (Otp) sign-ins.</summary>
    public LoginMethods? Method { get; set; }
}
