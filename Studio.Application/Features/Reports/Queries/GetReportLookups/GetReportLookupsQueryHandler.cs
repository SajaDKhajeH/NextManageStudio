using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Reports.Queries.GetReportLookups;

public class GetReportLookupsQueryHandler(IStudioUnitOfWork uow, ICurrentUserService currentUser)
    : IRequestHandler<GetReportLookupsQuery, Result<Dictionary<string, List<ReportLookupItemDto>>>>
{
    private static readonly string[] KnownReports =
        ["invoices", "payments", "expenses", "appointments", "production", "cheques", "tracking"];

    public async Task<Result<Dictionary<string, List<ReportLookupItemDto>>>> Handle(GetReportLookupsQuery request, CancellationToken ct)
    {
        var report = request.ReportId?.Trim();
        if (report is null || !KnownReports.Contains(report))
            return Result<Dictionary<string, List<ReportLookupItemDto>>>.Invalid("گزارش معتبر نیست");
        if (ReportRules.IsRestricted(report) && currentUser.Role != Studio.Domain.Enums.Roles.Admin)
            return Result<Dictionary<string, List<ReportLookupItemDto>>>.Forbidden("دسترسی به این گزارش فقط برای مدیر مجاز است.");

        var lookups = new Dictionary<string, List<ReportLookupItemDto>>();
        switch (report)
        {
            case "invoices":
                lookups["projectType"] = await ItemsAsync(Categories.ProjectType, ct);
                break;
            case "payments":
                lookups["method"] = await ItemsAsync(Categories.PayType, ct);
                lookups["registrar"] = await UsersAsync(ct);
                break;
            case "expenses":
                lookups["expenseType"] = await ItemsAsync(Categories.ExpenseType, ct);
                lookups["payer"] = await UsersAsync(ct);
                break;
            case "appointments":
                lookups["hall"] = await ItemsAsync(Categories.Hall, ct);
                break;
            case "cheques":
                lookups["bank"] = (await uow.Cheques.AsNoTracking()
                        .Where(c => c.BankName != null && c.BankName != "")
                        .Select(c => c.BankName).Distinct().OrderBy(b => b).Take(200).ToListAsync(ct))
                    .Select(b => new ReportLookupItemDto { Value = b, Label = b }).ToList();
                break;
            case "tracking":
                lookups["trackingType"] = await ItemsAsync(Categories.TrackType, ct);
                break;
        }
        return Result<Dictionary<string, List<ReportLookupItemDto>>>.Ok(lookups);
    }

    /// <summary>Items of a category, active ones first (inactive items stay selectable: old records still use them).</summary>
    private async Task<List<ReportLookupItemDto>> ItemsAsync(Categories category, CancellationToken ct)
    {
        var categoryId = (short)category;
        var items = await uow.Items.AsNoTracking()
            .Where(i => i.CategoryId == categoryId)
            .OrderByDescending(i => i.Active).ThenBy(i => i.Priority).ThenBy(i => i.Title)
            .Select(i => new { i.Id, i.Title, i.Active })
            .ToListAsync(ct);
        return items.Select(i => new ReportLookupItemDto { Value = i.Id.ToString(), Label = i.Active ? i.Title : i.Title + " (غیرفعال)" }).ToList();
    }

    private async Task<List<ReportLookupItemDto>> UsersAsync(CancellationToken ct)
    {
        var users = await uow.Users.AsNoTracking()
            .OrderByDescending(u => u.Active).ThenBy(u => u.FirstName).ThenBy(u => u.LastName)
            .Select(u => new { u.Id, u.FirstName, u.LastName })
            .ToListAsync(ct);
        return users.Select(u => new ReportLookupItemDto { Value = u.Id.ToString(), Label = (u.FirstName + " " + u.LastName).Trim() }).ToList();
    }
}
