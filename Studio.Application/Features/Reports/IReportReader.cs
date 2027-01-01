using Studio.Domain.Enums;

namespace Studio.Application.Features.Reports;

public sealed record MoneyFacts(decimal Sales, int SalesCount, decimal Tax, decimal Received, decimal Refunds, int RefundCount, decimal Expenses)
{
    public decimal Net => Received - Refunds - Expenses;
}

public sealed record ProjectCounts(int New, int Finished, int Failed);

/// <summary>Photo, album or film work of a project time. <paramref name="Day"/> = when it was due, or was done.</summary>
public sealed record WorkFact(ProjectWorkKind Kind, long Id, long ProjectId, string Customer, string Code, long? UserId, string Day, int Photos, long FamilyId);

public sealed record ReturnFact(long Id, ProjectWorkKind Kind, long ProjectId, string Customer, string Code, string From, string To, string Reason,
    bool IsCorrection, string Day, long ById, IReadOnlyList<long> WorkerIds, long FamilyId);

public sealed record AppointmentTotals(int Done, int BusyMinutes, int Remaining, int Canceled);

/// <summary>One person on the team of one project time.</summary>
public sealed record TeamFact(long UserId, long TimeId, long ProjectId, string Customer, string Code, string Day, string RoleTitle, long FamilyId);

/// <summary>An appointment somebody booked.</summary>
public sealed record BookingFact(long UserId, long Id, string Customer, long? ProjectId, string Day, string BookedOn, long FamilyId);

/// <summary>Lists that are read a page at a time. The others come from the figures themselves.</summary>
public enum ReportList : byte
{
    Sales = 1, Receipts = 2, Refunds = 3, Expenses = 4, Debtors = 5, Cheques = 6,
    NewProjects = 7, FinishedProjects = 8, ActiveProjects = 9, FailedProjects = 10,
    Appointments = 11, RemainingAppointments = 12, CanceledAppointments = 13, NewCustomers = 14,
    /// <summary>From the facts of the section, not from a query of their own.</summary>
    Overdue = 15, Returns = 16, PersonWorks = 17, PersonOverdue = 18, PersonReturns = 19, IncompleteProjects = 20
}

/// <param name="Key">Narrows the list to one share: a payment method, expense type, cheque status, hall, cause …</param>
public sealed record ReportListRequest(ReportList List, ReportScope Scope, string Key, string Search, int Skip, int Take);

/// <summary>Everything the management reports read. Tenant and soft-delete filters apply; nothing is written.</summary>
public interface IReportReader
{
    Task<List<ReportOptionDto>> LocationsAsync(CancellationToken ct);
    /// <summary>The oldest day with an invoice, payment or appointment; null = none.</summary>
    Task<string> FirstDayAsync(CancellationToken ct);

    Task<MoneyFacts> MoneyAsync(ReportScope scope, CancellationToken ct);
    Task<List<ReportMonthDto>> MonthsAsync(IReadOnlyList<string> months, long? locationId, CancellationToken ct);
    Task<List<ReportShareDto>> ReceiptMethodsAsync(ReportScope scope, CancellationToken ct);
    Task<List<ReportShareDto>> ExpenseTypesAsync(ReportScope scope, CancellationToken ct);
    /// <summary>What the customers owe today, whatever the period.</summary>
    Task<(int Count, decimal Sum)> DebtAsync(CancellationToken ct);
    /// <summary>Waiting, overdue and bounced as they stand today; cleared in the period.</summary>
    Task<List<ReportChequesDto>> ChequesAsync(ReportScope scope, string today, CancellationToken ct);

    Task<ProjectCounts> ProjectCountsAsync(ReportScope scope, CancellationToken ct);
    Task<int> ActiveProjectsAsync(long? locationId, CancellationToken ct);
    Task<List<ReportShareDto>> FailReasonsAsync(ReportScope scope, CancellationToken ct);
    /// <summary>Unfinished work whose delivery day has passed, oldest first.</summary>
    Task<List<WorkFact>> OverdueAsync(string today, long? locationId, CancellationToken ct);
    /// <summary>Newest first.</summary>
    Task<List<ReturnFact>> ReturnsAsync(ReportScope scope, CancellationToken ct);
    /// <summary>Projects whose first invoice is dated in one of the periods.</summary>
    Task<List<ProfitFacts>> ProfitAsync(IReadOnlyList<ReportPeriod> periods, long? locationId, bool isToman, CancellationToken ct);
    Task<ProfitFacts> ProfitAsync(long projectId, bool isToman, CancellationToken ct);

    Task<AppointmentTotals> AppointmentsAsync(ReportScope scope, string today, CancellationToken ct);
    Task<int> InvoicesWithoutProjectAsync(ReportScope scope, CancellationToken ct);
    Task<int> NewCustomersAsync(ReportScope scope, CancellationToken ct);
    /// <summary>Halls with an appointment or a shift in the period.</summary>
    Task<List<ReportHallDto>> HallsAsync(ReportScope scope, CancellationToken ct);
    Task<List<ReportShareDto>> CancelCausesAsync(ReportScope scope, CancellationToken ct);
    Task<List<ReportShareDto>> BookingMethodsAsync(ReportScope scope, CancellationToken ct);
    Task<List<ReportShareDto>> DiscoveryAsync(ReportScope scope, CancellationToken ct);

    /// <summary>Work finished in the period: marked done, else the day the project reached the last step or was finished.</summary>
    Task<List<WorkFact>> DoneWorksAsync(ReportScope scope, CancellationToken ct);
    Task<List<TeamFact>> TeamAsync(ReportScope scope, CancellationToken ct);
    Task<List<BookingFact>> BookingsAsync(ReportScope scope, CancellationToken ct);
    Task<Dictionary<long, (string Name, List<string> Roles)>> PeopleAsync(IReadOnlyCollection<long> userIds, CancellationToken ct);

    /// <summary>One page of a list, with the count and sum of all of it. Null = not a list of this reader.</summary>
    Task<ReportRowsDto> RowsAsync(ReportListRequest request, string today, CancellationToken ct);
}
