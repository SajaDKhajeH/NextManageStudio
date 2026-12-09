namespace Studio.Application.Features.Finance.Ledger;

/// <summary>
/// Loads <see cref="FamilyLedger"/>s: four flat, tenant-filtered, no-tracking queries for any number of families (no
/// per-row queries), so a list page computes the balances of all its customers at once.
/// </summary>
public static class FamilyLedgerReader
{
    public static async Task<FamilyLedger> LoadAsync(IStudioUnitOfWork uow, long familyId, CancellationToken ct, bool withProjects = true)
        => (await LoadManyAsync(uow, [familyId], ct, withProjects))[familyId];

    public static async Task<Dictionary<long, FamilyLedger>> LoadManyAsync(IStudioUnitOfWork uow, IReadOnlyCollection<long> familyIds,
        CancellationToken ct, bool withProjects = false)
    {
        var ids = familyIds.Distinct().ToList();
        if (ids.Count == 0)
            return new Dictionary<long, FamilyLedger>();

        var rows = await uow.Transactions.AsNoTracking()
            .Where(t => ids.Contains(t.FamilyId))
            .Select(t => new LedgerRow
            {
                Id = t.Id,
                FamilyId = t.FamilyId,
                InvoiceId = t.InvoiceId,
                ProjectId = t.ProjectId,
                ScheduleId = t.ScheduleId,
                PayRegard = t.PayRegard,
                Bed = t.BedPrice,
                Bes = t.BesPrice,
                IsVoided = t.IsVoided,
                VoidReason = t.VoidReason,
                VoidOfId = t.VoidOfTransactionId,
                RemainderToCredit = t.RemainderToCredit,
                OnlinePaymentId = t.OnlinePaymentId,
                Date = t.Date,
                MiladiDate = t.MiladiDate,
                PayType = t.PayType == null ? null : t.PayType.Title,
                Description = t.Description
            })
            .ToListAsync(ct);

        var invoices = await uow.Invoices.AsNoTracking()
            .Where(i => ids.Contains(i.FamilyId))
            .Select(i => new LedgerInvoiceInfo
            {
                Id = i.Id,
                FamilyId = i.FamilyId,
                Number = i.InvoiceNumber,
                Date = i.Date,
                DateMiladi = i.DateMiladi,
                ProjectId = i.ProjectId
            })
            .ToListAsync(ct);

        var allocations = await uow.PaymentAllocations.AsNoTracking()
            .Where(a => ids.Contains(a.Payment.FamilyId))
            .Select(a => new LedgerAllocationRow
            {
                Id = a.Id,
                FamilyId = a.Payment.FamilyId,
                PaymentId = a.PaymentId,
                InvoiceId = a.InvoiceId,
                RefundId = a.RefundTransactionId,
                Amount = a.Amount
            })
            .ToListAsync(ct);

        List<LedgerProjectInfo> projects = [];
        if (withProjects)
        {
            projects = await uow.Projects.AsNoTracking()
                .Where(p => ids.Contains(p.FamilyId))
                .Select(p => new LedgerProjectInfo { Id = p.Id, FamilyId = p.FamilyId, Code = p.Code, Title = p.Title })
                .ToListAsync(ct);
            var projectIds = projects.Select(p => p.Id).ToList();
            var types = (await uow.ProjectProjectTypes.AsNoTracking()
                    .Where(x => projectIds.Contains(x.ProjectId))
                    .OrderBy(x => x.Id)
                    .Select(x => new { x.ProjectId, x.ProjectType.Title })
                    .ToListAsync(ct))
                .ToLookup(x => x.ProjectId, x => x.Title);
            foreach (var p in projects)
            {
                var typeTitles = string.Join("، ", types[p.Id].Where(t => !string.IsNullOrWhiteSpace(t)));
                if (!string.IsNullOrWhiteSpace(typeTitles))
                    p.Title = typeTitles;
            }
        }

        var rowsOf = rows.ToLookup(x => x.FamilyId);
        var invoicesOf = invoices.ToLookup(x => x.FamilyId);
        var allocationsOf = allocations.ToLookup(x => x.FamilyId);
        var projectsOf = projects.ToLookup(x => x.FamilyId);
        return ids.ToDictionary(id => id, id => new FamilyLedger(id, rowsOf[id], invoicesOf[id], allocationsOf[id], projectsOf[id]));
    }
}
