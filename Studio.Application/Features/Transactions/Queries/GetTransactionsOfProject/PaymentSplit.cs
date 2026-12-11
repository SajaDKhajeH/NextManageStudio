namespace Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;

/// <summary>
/// Which projects one payment was spent on. A payment recorded for project A can settle invoices of project B; both
/// projects list it, show the full amount and the split, but count only their own share in their totals.
/// </summary>
public static class PaymentSplit
{
    public sealed record Allocation(long? InvoiceProjectId, string InvoiceProjectCode, decimal Amount, bool IsInvoice);

    /// <param name="price">Full amount of the payment.</param>
    /// <param name="paymentProjectId">The project the payment was recorded for.</param>
    /// <param name="paymentProjectCode">Its code.</param>
    /// <param name="remainderIsProjectPrepayment">The unallocated remainder is that project's prepayment (not free credit).</param>
    /// <param name="remainderIsFreeCredit">The unallocated remainder is the customer's free credit.</param>
    /// <param name="listedByOwnRow">The payment is the project's own (recorded for it), so an unexplained remainder is its.</param>
    public static (List<PaymentPartDto> Parts, decimal ThisProjectAmount) Build(
        decimal price,
        long? paymentProjectId,
        string paymentProjectCode,
        bool remainderIsProjectPrepayment,
        bool remainderIsFreeCredit,
        bool listedByOwnRow,
        IReadOnlyCollection<Allocation> allocations,
        long? currentProjectId)
    {
        var byProject = new Dictionary<long, (string Code, decimal Amount)>();
        void Add(long id, string code, decimal amount)
        {
            byProject[id] = byProject.TryGetValue(id, out var cur)
                ? (cur.Code ?? code, cur.Amount + amount)
                : (code, amount);
        }

        foreach (var a in allocations.Where(a => a.IsInvoice && a.InvoiceProjectId != null))
            Add(a.InvoiceProjectId.Value, a.InvoiceProjectCode, a.Amount);

        var remaining = price - allocations.Sum(a => a.Amount);
        decimal credit = 0, unexplained = 0;
        if (remaining > 0)
        {
            if (remainderIsProjectPrepayment && paymentProjectId != null)
                Add(paymentProjectId.Value, paymentProjectCode, remaining);
            else if (remainderIsFreeCredit)
                credit = remaining;
            else
                unexplained = remaining;
        }

        var thisAmount = currentProjectId != null && byProject.TryGetValue(currentProjectId.Value, out var mine) ? mine.Amount : 0m;
        // Rows without split information (payments from before allocations existed) keep counting in full for their own project.
        if (unexplained > 0 && listedByOwnRow)
            thisAmount += unexplained;
        if (currentProjectId == null)
            thisAmount = price;

        var parts = byProject
            .Select(p => new PaymentPartDto
            {
                ProjectCode = p.Value.Code ?? p.Key.ToString(),
                Amount = p.Value.Amount,
                IsCurrentProject = currentProjectId == p.Key
            })
            .OrderByDescending(p => p.IsCurrentProject).ThenByDescending(p => p.Amount)
            .ToList();
        if (credit > 0)
            parts.Add(new PaymentPartDto { IsFreeCredit = true, Amount = credit });
        return (parts, thisAmount);
    }
}
