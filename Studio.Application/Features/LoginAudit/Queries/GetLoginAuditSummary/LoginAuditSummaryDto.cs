namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;

public sealed class LoginAuditSummaryDto
{
    /// <summary>The period actually used (UTC), after defaults were applied.</summary>
    public DateTime FromUtc { get; set; }
    public DateTime ToUtc { get; set; }

    /// <summary>Security events are being recorded, so the page offers its event filter. They are in none of these counts.</summary>
    public bool SecurityEventsAvailable { get; set; }

    public int Total { get; set; }
    /// <summary>Sign-ins that issued a token.</summary>
    public int Succeeded { get; set; }
    /// <summary>Refused attempts (any failure outcome).</summary>
    public int Failed { get; set; }
    /// <summary>Valid credentials of a multi-role user, awaiting the role choice (not a failure, not a session).</summary>
    public int RoleSelectionRequired { get; set; }
    /// <summary>Distinct people with at least one successful sign-in.</summary>
    public int UniqueUsers { get; set; }

    /// <summary>Every outcome that occurred, most frequent first.</summary>
    public List<LoginAuditCountDto> ByOutcome { get; set; } = [];
    public List<LoginAuditCountDto> ByMethod { get; set; } = [];
    /// <summary>One entry per UTC day of the period, including days without activity.</summary>
    public List<LoginAuditDailyDto> Daily { get; set; } = [];
    /// <summary>IP addresses with the most refused attempts (brute-force hints).</summary>
    public List<LoginAuditTopSourceDto> TopFailedIpAddresses { get; set; } = [];
    /// <summary>User names / mobile numbers with the most refused attempts.</summary>
    public List<LoginAuditTopSourceDto> TopFailedIdentifiers { get; set; } = [];
}

public sealed class LoginAuditCountDto
{
    public string Key { get; set; }
    public int Count { get; set; }
}

public sealed class LoginAuditDailyDto
{
    /// <summary>UTC day (time 00:00:00).</summary>
    public DateTime Date { get; set; }
    public int Succeeded { get; set; }
    public int Failed { get; set; }
}

public sealed class LoginAuditTopSourceDto
{
    public string Value { get; set; }
    public int FailedCount { get; set; }
}
