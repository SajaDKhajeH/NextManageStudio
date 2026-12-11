using Studio.Shared.Extentions;

namespace Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;

public class GetAllPaymentsOfProjectQueryHandler(IStudioUnitOfWork uow) : IRequestHandler<GetAllPaymentsOfProjectQuery, List<PaymentsOfProjectDto>>
{
    public async Task<List<PaymentsOfProjectDto>> Handle(GetAllPaymentsOfProjectQuery request, CancellationToken ct)
    {
        if ((request.ProjectId ?? 0) == 0 && (request.ScheduleId ?? 0) == 0)
        {
            return new List<PaymentsOfProjectDto>();
        }

        var query = uow.Transactions.AsQueryable();

        // Finance V3: counter-entries of a void are not listed (the voided row is, flagged).
        query = query.Where(x => x.VoidOfTransactionId == null);

        var currentProjectId = (request.ProjectId ?? 0) > 0 ? request.ProjectId : null;
        if (currentProjectId != null)
        {
            // The project's own payments (recorded for it) plus payments of other projects that paid its invoices.
            query = query.Where(x => (x.ProjectId != null && x.ProjectId == request.ProjectId)
                || (x.Schedule != null && x.Schedule.ProjectId != null && x.Schedule.ProjectId == request.ProjectId)
                || uow.PaymentAllocations.Any(a => a.PaymentId == x.Id && a.InvoiceId != null && a.Invoice.ProjectId == request.ProjectId));
        }

        if ((request.ScheduleId ?? 0) > 0)
        {
            query = query.Where(x => x.ScheduleId != null && x.ScheduleId == request.ScheduleId);
        }

        var payments = await query
            .Join(uow.Persons, p => p.CreatedById, u => u.Id, (p, u) => new { t = p, U = u })
            .Select(x => new PaymentsOfProjectDto
            {
                Id = x.t.Id,
                Bank = x.t.CashBank.Title ?? "-",
                Creator = $"{x.U.FirstName} {x.U.LastName}",
                DateTime = x.t.MiladiDate.ToShamsiWithTime(),
                PayType = x.t.PayType.Title ?? "-",
                Price = x.t.BesPrice,
                TrackingCode = x.t.TrackingCode,
                IsVoided = x.t.IsVoided,
                VoidReason = x.t.VoidReason
            }).ToListAsync(ct);

        // Finance V3: allocations of the listed payments in one query; the unallocated part of a project payment is
        // shown as that project's prepayment (empty list = free credit).
        var ids = payments.Select(p => p.Id).ToList();
        var allocations = (await uow.PaymentAllocations.AsNoTracking()
                .Where(a => ids.Contains(a.PaymentId))
                .Select(a => new
                {
                    a.PaymentId,
                    a.Id,
                    a.InvoiceId,
                    InvoiceNumber = (int?)a.Invoice.InvoiceNumber,
                    InvoiceProjectId = a.Invoice.ProjectId,
                    ProjectCode = a.Invoice.Project == null ? null : a.Invoice.Project.Code,
                    a.Amount
                })
                .ToListAsync(ct))
            .OrderBy(a => a.Id)
            .ToLookup(a => a.PaymentId);
        var receipts = await uow.Transactions.AsNoTracking()
            .Where(t => ids.Contains(t.Id))
            .Select(t => new
            {
                t.Id,
                t.BesPrice,
                t.RemainderToCredit,
                t.IsVoided,
                t.PayRegard,
                ProjectCode = t.Project == null ? null : t.Project.Code,
                t.ProjectId,
                ScheduleProjectId = t.Schedule == null ? null : t.Schedule.ProjectId
            })
            .ToDictionaryAsync(t => t.Id, ct);
        foreach (var p in payments)
        {
            var rows = allocations[p.Id].ToList();
            p.Allocations = rows.Where(a => a.InvoiceId != null).Select(a => new PaymentAllocationDto
            {
                InvoiceCode = a.InvoiceNumber?.ToString(),
                ProjectCode = a.ProjectCode,
                Amount = a.Amount
            }).ToList();
            if (receipts.TryGetValue(p.Id, out var r))
            {
                var isReceipt = !r.IsVoided && r.BesPrice > 0
                    && r.PayRegard is Domain.Enums.PayRegards.CustomerPay or Domain.Enums.PayRegards.ScheduleDeposit;
                var split = PaymentSplit.Build(
                    p.Price, r.ProjectId, r.ProjectCode,
                    remainderIsProjectPrepayment: isReceipt && r.ProjectId != null && !r.RemainderToCredit,
                    remainderIsFreeCredit: isReceipt && r.RemainderToCredit,
                    listedByOwnRow: currentProjectId != null && (r.ProjectId == currentProjectId || r.ScheduleProjectId == currentProjectId),
                    rows.Select(a => new PaymentSplit.Allocation(a.InvoiceProjectId, a.ProjectCode, a.Amount, a.InvoiceId != null)).ToList(),
                    currentProjectId);
                p.Parts = split.Parts;
                p.ThisProjectAmount = split.ThisProjectAmount;
                p.IsSplit = split.Parts.Any(x => !x.IsCurrentProject);
            }
            else
            {
                p.ThisProjectAmount = p.Price;
            }
            if (receipts.TryGetValue(p.Id, out r) && !r.IsVoided && r.BesPrice > 0 && r.ProjectId != null && !r.RemainderToCredit
                && r.PayRegard is Domain.Enums.PayRegards.CustomerPay or Domain.Enums.PayRegards.ScheduleDeposit)
            {
                var remaining = r.BesPrice - rows.Sum(a => a.Amount);
                if (remaining > 0)
                    p.Allocations.Add(new PaymentAllocationDto { ProjectCode = r.ProjectCode ?? r.ProjectId.ToString(), Amount = remaining });
            }
        }

        return payments;
    }
}
