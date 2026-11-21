namespace Studio.Application.Features.Reports.Queries.GetReportLookups;

/// <summary>
/// Dynamic filter options of one report (the tenant's own items / users / banks). Keys are the page's filter keys; filters
/// with a fixed option list (statuses, types) are not returned — the page already knows them. Restricted reports answer
/// Forbidden to anyone but an Admin, like the report itself.
/// </summary>
/// <param name="ReportId">Page report id: invoices, payments, expenses, appointments, production, cheques, tracking.</param>
public sealed record GetReportLookupsQuery(string ReportId) : IRequest<Result<Dictionary<string, List<ReportLookupItemDto>>>>;
