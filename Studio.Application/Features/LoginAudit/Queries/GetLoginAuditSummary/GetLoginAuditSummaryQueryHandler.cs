using Microsoft.Extensions.Options;
using Studio.Application.Features.Authentication;
using Studio.Domain.Enums;

namespace Studio.Application.Features.LoginAudit.Queries.GetLoginAuditSummary;

public class GetLoginAuditSummaryQueryHandler(
    IStudioUnitOfWork uow,
    IOptionsMonitor<SecurityAuditOptions> securityAudit)
    : IRequestHandler<GetLoginAuditSummaryQuery, Result<LoginAuditSummaryDto>>
{
    public async Task<Result<LoginAuditSummaryDto>> Handle(GetLoginAuditSummaryQuery request, CancellationToken ct)
    {
        var (from, to) = ResolvePeriod(request.From, request.To, DateTime.UtcNow);
        if (to <= from)
            return Result<LoginAuditSummaryDto>.Invalid("تاریخ پایان باید بعد از تاریخ شروع باشد");
        if ((to - from).TotalDays > LoginAuditRules.MaxSummaryDays)
            return Result<LoginAuditSummaryDto>.Invalid($"بازه گزارش نمی‌تواند بیشتر از {LoginAuditRules.MaxSummaryDays} روز باشد");

        // Sign-in attempts only: security events are never counted here.
        var query = uow.LoginAuditLogs.AsNoTracking()
            .Where(x => x.EventType == null && x.OccurredAtUtc >= from && x.OccurredAtUtc < to);
        if (request.Method.HasValue)
            query = query.Where(x => x.Method == request.Method.Value);

        // Counts per (method, outcome): totals, by-outcome and by-method are all folded from this one small result.
        var counts = await query
            .GroupBy(x => new { x.Method, x.Outcome })
            .Select(g => new { g.Key.Method, g.Key.Outcome, Count = g.Count() })
            .ToListAsync(ct);

        var perDay = await query
            .GroupBy(x => new { Day = x.OccurredAtUtc.Date, x.Outcome })
            .Select(g => new { g.Key.Day, g.Key.Outcome, Count = g.Count() })
            .ToListAsync(ct);

        var uniqueUsers = await query
            .Where(x => x.Outcome == LoginOutcomes.Succeeded && x.UserId != null)
            .Select(x => x.UserId)
            .Distinct()
            .CountAsync(ct);

        var failed = query.Where(x => LoginAuditRules.FailedOutcomes.Contains(x.Outcome));

        var topIps = await failed
            .Where(x => x.IpAddress != null)
            .GroupBy(x => x.IpAddress)
            .Select(g => new LoginAuditTopSourceDto { Value = g.Key, FailedCount = g.Count() })
            .OrderByDescending(x => x.FailedCount).ThenBy(x => x.Value)
            .Take(LoginAuditRules.TopSourcesCount)
            .ToListAsync(ct);

        var topIdentifiers = await failed
            .Where(x => x.AttemptedIdentifier != null)
            .GroupBy(x => x.AttemptedIdentifier)
            .Select(g => new LoginAuditTopSourceDto { Value = g.Key, FailedCount = g.Count() })
            .OrderByDescending(x => x.FailedCount).ThenBy(x => x.Value)
            .Take(LoginAuditRules.TopSourcesCount)
            .ToListAsync(ct);

        var summary = Build(
            from, to,
            counts.Select(x => (x.Method, x.Outcome, x.Count)),
            perDay.Select(x => (x.Day, x.Outcome, x.Count)),
            uniqueUsers, topIps, topIdentifiers);
        summary.SecurityEventsAvailable = securityAudit.CurrentValue.Enabled;
        return Result<LoginAuditSummaryDto>.Ok(summary);
    }

    /// <summary>Applies the defaults: <c>to</c> = now, <c>from</c> = <c>to</c> minus the default number of days.</summary>
    internal static (DateTime From, DateTime To) ResolvePeriod(DateTimeOffset? from, DateTimeOffset? to, DateTime utcNow)
    {
        var end = to?.UtcDateTime ?? utcNow;
        var start = from?.UtcDateTime ?? end.AddDays(-LoginAuditRules.DefaultSummaryDays);
        return (start, end);
    }

    /// <summary>Folds the grouped counts into the report (pure, so it is unit-testable without a database).</summary>
    internal static LoginAuditSummaryDto Build(
        DateTime from, DateTime to,
        IEnumerable<(LoginMethods Method, LoginOutcomes Outcome, int Count)> counts,
        IEnumerable<(DateTime Day, LoginOutcomes Outcome, int Count)> perDay,
        int uniqueUsers,
        List<LoginAuditTopSourceDto> topIps,
        List<LoginAuditTopSourceDto> topIdentifiers)
    {
        var countList = counts.ToList();
        int Sum(Func<LoginOutcomes, bool> match) => countList.Where(x => match(x.Outcome)).Sum(x => x.Count);

        var dailyLookup = perDay
            .GroupBy(x => x.Day.Date)
            .ToDictionary(
                g => g.Key,
                g => (Succeeded: g.Where(x => x.Outcome == LoginOutcomes.Succeeded).Sum(x => x.Count),
                      Failed: g.Where(x => LoginAuditRules.IsFailure(x.Outcome)).Sum(x => x.Count)));

        // One entry per UTC day touched by [from, to), including quiet days.
        var daily = new List<LoginAuditDailyDto>();
        for (var day = from.Date; day < to; day = day.AddDays(1))
        {
            dailyLookup.TryGetValue(day, out var d);
            daily.Add(new LoginAuditDailyDto { Date = DateTime.SpecifyKind(day, DateTimeKind.Utc), Succeeded = d.Succeeded, Failed = d.Failed });
        }

        return new LoginAuditSummaryDto
        {
            FromUtc = DateTime.SpecifyKind(from, DateTimeKind.Utc),
            ToUtc = DateTime.SpecifyKind(to, DateTimeKind.Utc),
            Total = countList.Sum(x => x.Count),
            Succeeded = Sum(o => o == LoginOutcomes.Succeeded),
            Failed = Sum(LoginAuditRules.IsFailure),
            RoleSelectionRequired = Sum(o => o == LoginOutcomes.RoleSelectionRequired),
            UniqueUsers = uniqueUsers,
            ByOutcome = countList.GroupBy(x => x.Outcome)
                .Select(g => new LoginAuditCountDto { Key = g.Key.ToString(), Count = g.Sum(x => x.Count) })
                .OrderByDescending(x => x.Count).ThenBy(x => x.Key).ToList(),
            ByMethod = countList.GroupBy(x => x.Method)
                .Select(g => new LoginAuditCountDto { Key = g.Key.ToString(), Count = g.Sum(x => x.Count) })
                .OrderByDescending(x => x.Count).ThenBy(x => x.Key).ToList(),
            Daily = daily,
            TopFailedIpAddresses = topIps,
            TopFailedIdentifiers = topIdentifiers
        };
    }
}
