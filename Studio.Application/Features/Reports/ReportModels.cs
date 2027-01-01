namespace Studio.Application.Features.Reports;

// What ManagementReports.aspx shows. Money is in the studio's current unit, days are "1405/10/01".

/// <param name="Previous">The same figure in the period compared with; null without a comparison.</param>
public sealed record ReportFigure(decimal Value, decimal? Previous);

/// <param name="CompareFrom">The days compared with; null without a comparison.</param>
/// <param name="Currency">تومان or ریال.</param>
public sealed record ReportHeaderDto(string From, string To, string CompareFrom, string CompareTo, string Today, string Currency);

/// <param name="Key">Opens the list behind the share, where there is one.</param>
public sealed record ReportShareDto(string Key, string Label, decimal Value, int Count);

public sealed record ReportMonthDto(string Month, decimal Sales, decimal Received);

/// <param name="Sales">Invoices dated in the period, after discount and without tax.</param>
/// <param name="Tax">The tax of those invoices, which is not the studio's income.</param>
/// <param name="Net">Received, less refunds and expenses.</param>
public sealed record ReportMoneyDto(ReportFigure Sales, int SalesCount, decimal Tax, ReportFigure Received, ReportFigure Refunds, int RefundCount,
    ReportFigure Expenses, ReportFigure Net);

/// <summary>One row of a list behind a figure.</summary>
public sealed class ReportRowDto
{
    public long Id { get; set; }
    public string Name { get; set; }
    /// <summary>Set where <see cref="Name"/> is a customer.</summary>
    public long? FamilyId { get; set; }
    public string Detail { get; set; }
    public string Date { get; set; }
    public string Person { get; set; }
    public decimal? Amount { get; set; }
    public long? ProjectId { get; set; }
    /// <summary>The list decides what it marks: a correction, for example.</summary>
    public bool Flag { get; set; }
}

public sealed record ReportRowsDto(List<ReportRowDto> Items, int Total, decimal Sum);

public sealed record ReportSummaryDto(ReportHeaderDto Header, ReportMoneyDto Money, List<ReportMonthDto> Months,
    List<ReportShareDto> OverdueWorks, int DebtorCount, decimal DebtSum, int OverdueChequeCount, decimal OverdueChequeSum,
    ReportFigure Profit, int IncompleteProjects, ReportFigure NewProjects, int FinishedProjects, ReportFigure Appointments, int Canceled,
    int Returns, int Corrections);

public sealed record ReportChequesDto(string Key, string Label, int Count, decimal Sum);

public sealed record ReportFinanceDto(ReportHeaderDto Header, ReportMoneyDto Money, List<ReportShareDto> Methods, List<ReportShareDto> ExpenseTypes,
    List<ReportRowDto> Debtors, int DebtorCount, decimal DebtSum, List<ReportChequesDto> Cheques);

/// <summary>Profit of the projects of one type, or of all.</summary>
public sealed record ReportTypeProfitDto(string Title, int Count, decimal Invoiced, decimal Wages, decimal Equipment, decimal Expenses, decimal Profit);

/// <param name="Complete">False = a cost is known to be missing, so the real profit is lower.</param>
public sealed record ReportProjectProfitDto(long Id, string Customer, string Code, string Type, string Date, decimal Invoiced, decimal Costs, decimal Profit, bool Complete,
    long FamilyId);

public sealed record ReportReturnsDto(string Key, string Label, int Returns, int Corrections);

/// <param name="WagesFrom">The first day staff pay counts work by rate; null = the studio does not use it, so only amounts typed in a project are known.</param>
/// <param name="WithoutProject">Invoices of the period that belong to no project; they are in the sales, not in the profit.</param>
public sealed record ReportProjectsDto(ReportHeaderDto Header, ReportFigure New, ReportFigure Finished, int Active, ReportFigure Failed, ReportFigure Profit,
    int IncompleteProjects, string WagesFrom, int WithoutProject, List<ReportTypeProfitDto> Types, ReportTypeProfitDto Total, List<ReportProjectProfitDto> Projects,
    List<ReportReturnsDto> Returns, List<ReportRowDto> RecentReturns, string ReturnsSince, List<ReportRowDto> Overdue, int OverdueCount, List<ReportShareDto> FailReasons);

/// <param name="Kind">wage, equipment or expense.</param>
/// <param name="Expected">Not certain yet: the work or the customer's payment is still ahead.</param>
public sealed record ReportCostLineDto(string Kind, string Title, string Detail, decimal Amount, bool Expected);

/// <param name="Missing">What is not entered yet, in words.</param>
public sealed record ReportProfitDetailDto(long Id, string Customer, string Code, string Type, string Date, decimal Invoiced, List<ReportCostLineDto> Lines,
    decimal Costs, decimal Profit, List<string> Missing, string Currency, long FamilyId);

/// <param name="WorkMinutes">Working time of the hall by its shifts; 0 = no shift was entered.</param>
public sealed record ReportHallDto(string Key, string Title, int Count, int BusyMinutes, int WorkMinutes);

/// <param name="Remaining">Appointments of the period that are still ahead.</param>
public sealed record ReportAppointmentsDto(ReportHeaderDto Header, ReportFigure Done, int Remaining, ReportFigure BusyMinutes, int WorkMinutes,
    ReportFigure Canceled, int All, ReportFigure NewCustomers, List<ReportHallDto> Halls, List<ReportShareDto> CancelCauses, List<ReportShareDto> Methods,
    List<ReportShareDto> Discovery);

public sealed record ReportPersonDto(long UserId, string Name, List<string> Roles, int Times, int Photos, int SelectedPhotos, int Albums, int Films,
    int Appointments, int Overdue, int Returns, int Corrections);

public sealed record ReportStaffDto(ReportHeaderDto Header, List<ReportPersonDto> People, int Unassigned, string ReturnsSince);

public sealed record ReportOptionDto(long Id, string Title);

/// <param name="FirstYear">The year of the oldest invoice, payment or appointment.</param>
public sealed record ReportOptionsDto(string Today, int FirstYear, string Currency, List<ReportOptionDto> Locations);

/// <summary>One sheet of the Excel file; cells are text, numbers or empty.</summary>
public sealed record ReportSheet(string Name, IReadOnlyList<string> Headers, IReadOnlyList<object[]> Rows);

public interface IReportExporter
{
    byte[] Export(IReadOnlyList<ReportSheet> sheets);
}
