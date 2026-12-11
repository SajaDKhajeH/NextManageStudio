using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Finance.Ledger;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerBalances;

/// <summary>Set-based read model of the page: no query per customer; tenant filters apply to every set.</summary>
public static class CustomerBalanceReader
{
    public sealed class BalanceRow
    {
        public long FamilyId { get; set; }
        public decimal Net { get; set; }
        public DateTime? LastPaymentAt { get; set; }
        public string Title { get; set; }
        public string FatherMobile { get; set; }
        public string MotherMobile { get; set; }
    }

    public static async Task<bool> IsTomanAsync(IStudioUnitOfWork uow, int tenantId, CancellationToken ct)
        => await uow.Settings.AsNoTracking().Where(x => x.TenantId == tenantId && x.Key == SettingKeys.IsToman)
            .Select(x => x.Value).SingleOrDefaultAsync(ct) == "1";

    /// <summary>One row per family whose net balance is not zero, with the filter applied.</summary>
    public static IQueryable<BalanceRow> Query(IStudioUnitOfWork uow, CustomerBalanceCriteria c)
    {
        // Receipts: the same rule as Transaction.IsAllocatableReceipt.
        var balances = uow.Transactions.AsNoTracking()
            .GroupBy(t => t.FamilyId)
            .Select(g => new
            {
                FamilyId = g.Key,
                Net = g.Sum(t => t.BedPrice - t.BesPrice),
                LastPaymentAt = g.Where(t => !t.IsVoided && t.VoidOfTransactionId == null && t.BesPrice > 0
                        && (t.PayRegard == PayRegards.CustomerPay || t.PayRegard == PayRegards.ScheduleDeposit))
                    .Max(t => (DateTime?)t.MiladiDate)
            })
            .Where(x => x.Net != 0);

        var query = from b in balances
                    join f in uow.Families.AsNoTracking() on b.FamilyId equals f.Id
                    select new BalanceRow
                    {
                        FamilyId = b.FamilyId,
                        Net = b.Net,
                        LastPaymentAt = b.LastPaymentAt,
                        Title = f.Title,
                        FatherMobile = f.Father.Mobile,
                        MotherMobile = f.Mother.Mobile
                    };

        if (c.FamilyId != null)
            query = query.Where(x => x.FamilyId == c.FamilyId);
        if (c.Status == "debtor")
            query = query.Where(x => x.Net > 0);
        else if (c.Status == "creditor")
            query = query.Where(x => x.Net < 0);
        if (c.MinDebtExclusive != null)
            query = query.Where(x => x.Net > c.MinDebtExclusive);

        if (c.Text != null)
        {
            var text = c.Text;
            var digits = c.MobileDigits;
            query = query.Where(x => uow.Families.Any(f => f.Id == x.FamilyId
                && (f.Title.Contains(text)
                    || (f.Father.FirstName + " " + f.Father.LastName).Contains(text)
                    || (f.Mother.FirstName + " " + f.Mother.LastName).Contains(text)
                    || digits != null && (f.Father.Mobile.Contains(digits) || f.Mother.Mobile.Contains(digits)))));
        }

        if (c.RegisteredFrom != null || c.RegisteredToExclusive != null)
        {
            var from = c.RegisteredFrom;
            var to = c.RegisteredToExclusive;
            query = query.Where(x => uow.Families.Any(f => f.Id == x.FamilyId
                && (from == null || f.CreationTime >= from) && (to == null || f.CreationTime < to)));
        }

        if (c.TagIds.Length > 0)
        {
            var tagIds = c.TagIds;
            // ANY of the tags; EXISTS, so a family with several matching tags still counts once.
            query = query.Where(x => uow.FamilyTags.Any(ft => ft.FamilyId == x.FamilyId && tagIds.Contains(ft.TagId)));
        }

        return query;
    }

    public static IQueryable<BalanceRow> Ordered(IQueryable<BalanceRow> query, string sort) => sort switch
    {
        "creditDesc" => query.OrderBy(x => x.Net).ThenBy(x => x.FamilyId),
        "lastPaymentDesc" => query.OrderBy(x => x.LastPaymentAt == null).ThenByDescending(x => x.LastPaymentAt).ThenBy(x => x.FamilyId),
        "lastPaymentAsc" => query.OrderBy(x => x.LastPaymentAt == null).ThenBy(x => x.LastPaymentAt).ThenBy(x => x.FamilyId),
        "nameAsc" => query.OrderBy(x => x.Title).ThenBy(x => x.FamilyId),
        _ => query.OrderByDescending(x => x.Net).ThenBy(x => x.FamilyId)
    };

    public static async Task<CustomerBalanceSummaryDto> SummaryAsync(IQueryable<BalanceRow> query, CancellationToken ct)
    {
        var s = await query.GroupBy(_ => 1).Select(g => new
        {
            Debt = g.Sum(x => x.Net > 0 ? x.Net : 0),
            Credit = g.Sum(x => x.Net < 0 ? -x.Net : 0),
            Debtors = g.Count(x => x.Net > 0),
            Creditors = g.Count(x => x.Net < 0)
        }).SingleOrDefaultAsync(ct);
        return s == null
            ? new CustomerBalanceSummaryDto()
            : new CustomerBalanceSummaryDto
            {
                DebtTotal = CustomerBalanceRules.Whole(s.Debt),
                CreditTotal = CustomerBalanceRules.Whole(s.Credit),
                DebtorCount = s.Debtors,
                CreditorCount = s.Creditors
            };
    }

    /// <summary>Completes the rows of one page: tags, last activity dates, refundable credit, capabilities, version.</summary>
    public static async Task<List<CustomerBalanceRowDto>> BuildRowsAsync(IStudioUnitOfWork uow, IReadOnlyList<BalanceRow> rows,
        bool canRefundRole, CancellationToken ct)
    {
        if (rows.Count == 0)
            return [];
        var ids = rows.Select(r => r.FamilyId).ToList();
        var today = DateTime.Now.ToShamsi();

        var tags = (await uow.FamilyTags.AsNoTracking().Where(ft => ids.Contains(ft.FamilyId))
                .Select(ft => new { ft.FamilyId, ft.TagId, ft.Tag.Title, ft.Tag.Priority, GroupPriority = ft.Tag.Group.Priority })
                .ToListAsync(ct))
            .ToLookup(x => x.FamilyId);

        // Latest non-cancelled appointment up to today.
        var schedules = (await uow.Schedules.AsNoTracking()
                .Where(s => ids.Contains(s.FamilyId) && !s.IsCanceled && string.Compare(s.Date, today) <= 0)
                .GroupBy(s => s.FamilyId).Select(g => new { FamilyId = g.Key, Date = g.Max(s => s.Date) })
                .ToListAsync(ct))
            .ToDictionary(x => x.FamilyId, x => x.Date);

        // Project start = the earliest date of the project's times; the latest start up to today.
        var starts = (await uow.ProjectTimes.AsNoTracking().Where(t => ids.Contains(t.Project.FamilyId))
                .GroupBy(t => new { t.Project.FamilyId, t.ProjectId })
                .Select(g => new { g.Key.FamilyId, Start = g.Min(t => t.Date) })
                .ToListAsync(ct))
            .Where(x => !string.IsNullOrEmpty(x.Start) && string.CompareOrdinal(x.Start, today) <= 0)
            .GroupBy(x => x.FamilyId)
            .ToDictionary(g => g.Key, g => g.Max(x => x.Start));

        // Amount and date of the SAME latest receipt (date/time, then id).
        var receipts = (await uow.Transactions.AsNoTracking()
                .Where(t => ids.Contains(t.FamilyId) && !t.IsVoided && t.VoidOfTransactionId == null && t.BesPrice > 0
                    && (t.PayRegard == PayRegards.CustomerPay || t.PayRegard == PayRegards.ScheduleDeposit))
                .GroupBy(t => t.FamilyId)
                .Select(g => g.OrderByDescending(t => t.MiladiDate).ThenByDescending(t => t.Id)
                    .Select(t => new { t.FamilyId, t.Date, Amount = t.BesPrice }).First())
                .ToListAsync(ct))
            .ToDictionary(x => x.FamilyId);

        var ledgers = await FamilyLedgerReader.LoadManyAsync(uow, ids, ct);

        return rows.Select(r =>
        {
            var ledger = ledgers[r.FamilyId];
            var debtor = r.Net > 0;
            var refundable = debtor ? 0 : Math.Min(ledger.UsableFreeCredit, -r.Net);
            receipts.TryGetValue(r.FamilyId, out var last);
            return new CustomerBalanceRowDto
            {
                FamilyId = r.FamilyId,
                CustomerName = r.Title,
                FatherMobile = string.IsNullOrWhiteSpace(r.FatherMobile) ? null : r.FatherMobile,
                MotherMobile = string.IsNullOrWhiteSpace(r.MotherMobile) ? null : r.MotherMobile,
                Tags = tags[r.FamilyId].OrderBy(t => t.GroupPriority).ThenBy(t => t.Priority).ThenBy(t => t.Title)
                    .Select(t => new CustomerBalanceTagDto { Id = t.TagId, Title = t.Title }).ToList(),
                LastScheduleDate = schedules.GetValueOrDefault(r.FamilyId),
                LastProjectDate = starts.GetValueOrDefault(r.FamilyId),
                LastPaymentDate = last?.Date,
                LastPaymentAmount = last == null ? null : CustomerBalanceRules.Whole(last.Amount),
                Status = CustomerBalanceRules.Status(r.Net),
                BalanceAmount = CustomerBalanceRules.Whole(Math.Abs(r.Net)),
                RefundableAmount = CustomerBalanceRules.Whole(refundable),
                CanReceive = debtor,
                CanRefund = !debtor && canRefundRole && refundable > 0,
                BalanceVersion = CustomerBalanceRules.BalanceVersion(ledger)
            };
        }).ToList();
    }
}
