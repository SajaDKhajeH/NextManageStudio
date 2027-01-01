using Studio.Domain.Enums;

namespace Studio.Application.Features.Transactions.Queries.GetPaymentBreakdown;

/// <summary>
/// What one customer payment was spent on: the invoices it settled, refunds, and the part left as prepayment / credit.
/// For a refund row: the payments whose money was given back.
/// </summary>
public record GetPaymentBreakdownQuery(long PaymentId) : IRequest<Result<PaymentBreakdownDto>>;

public class PaymentBreakdownDto
{
    public long PaymentId { get; set; }
    public long FamilyId { get; set; }
    public string Family { get; set; }
    public decimal Price { get; set; }
    public string ProjectTitle { get; set; }
    public List<PaymentBreakdownInvoiceDto> Invoices { get; set; } = [];
    public List<PaymentBreakdownRefundDto> Refunds { get; set; } = [];
    /// <summary>Part of the payment no invoice or refund uses.</summary>
    public decimal RemainderAmount { get; set; }
    /// <summary>«پیش‌پرداخت پروژه» or «اعتبار قابل استفاده مشتری».</summary>
    public string RemainderLabel { get; set; }
    /// <summary>Voided payment (also a bounced / returned cheque): the money was never received, nothing remains of it.</summary>
    public bool IsVoided { get; set; }
    /// <summary>The row is money paid back to the customer; only <see cref="Sources"/> is filled.</summary>
    public bool IsRefund { get; set; }
    public List<PaymentBreakdownSourceDto> Sources { get; set; } = [];
}

public class PaymentBreakdownSourceDto
{
    public decimal Amount { get; set; }
    /// <summary>Jalali date of the receipt the refunded money came from.</summary>
    public string Date { get; set; }
}

public class PaymentBreakdownInvoiceDto
{
    public long InvoiceId { get; set; }
    public int InvoiceNumber { get; set; }
    public string Date { get; set; }
    public string ProjectTitle { get; set; }
    public decimal FinalPrice { get; set; }
    public decimal Amount { get; set; }
    public string Kind { get; set; }
}

public class PaymentBreakdownRefundDto
{
    public decimal Amount { get; set; }
    public string Date { get; set; }
}

public class GetPaymentBreakdownQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetPaymentBreakdownQuery, Result<PaymentBreakdownDto>>
{
    public async Task<Result<PaymentBreakdownDto>> Handle(GetPaymentBreakdownQuery request, CancellationToken ct)
    {
        PayRegards[] regards = [PayRegards.CustomerPay, PayRegards.ScheduleDeposit, PayRegards.CreditRefund];

        var payment = await uow.Transactions
            .AsNoTracking()
            .Where(x => x.Id == request.PaymentId && regards.Contains(x.PayRegard))
            .Select(x => new
            {
                x.Id,
                x.FamilyId,
                Family = x.Family.Title,
                Price = x.BedPrice == 0 ? x.BesPrice : x.BedPrice,
                x.RemainderToCredit,
                x.IsVoided,
                x.ProjectId,
                x.PayRegard,
                ProjectTitle = x.Project == null ? null : x.Project.Title
            })
            .FirstOrDefaultAsync(ct);

        if (payment == null)
            return Result<PaymentBreakdownDto>.NotFound("پرداخت پیدا نشد");

        if (payment.PayRegard == PayRegards.CreditRefund)
        {
            var sources = await uow.PaymentAllocations
                .AsNoTracking()
                .Where(a => a.RefundTransactionId == request.PaymentId)
                .OrderBy(a => a.Id)
                .Select(a => new PaymentBreakdownSourceDto { Amount = a.Amount, Date = a.Payment.Date })
                .ToListAsync(ct);

            return Result<PaymentBreakdownDto>.Ok(new PaymentBreakdownDto
            {
                PaymentId = payment.Id,
                FamilyId = payment.FamilyId,
                Family = payment.Family,
                Price = payment.Price,
                IsVoided = payment.IsVoided,
                IsRefund = true,
                Sources = sources
            });
        }

        var allocations = await uow.PaymentAllocations
            .AsNoTracking()
            .Where(a => a.PaymentId == request.PaymentId)
            .OrderBy(a => a.Id)
            .Select(a => new
            {
                a.InvoiceId,
                a.RefundTransactionId,
                a.Amount,
                a.Kind,
                InvoiceNumber = a.Invoice == null ? 0 : a.Invoice.InvoiceNumber,
                InvoiceDate = a.Invoice == null ? null : a.Invoice.Date,
                InvoiceProject = a.Invoice == null || a.Invoice.Project == null ? null : a.Invoice.Project.Title,
                InvoiceFinal = a.Invoice == null ? 0m : a.Invoice.SumPrice + a.Invoice.TaxPrice - a.Invoice.SumDiscount,
                RefundDate = a.RefundTransaction == null ? null : a.RefundTransaction.Date
            })
            .ToListAsync(ct);

        var dto = new PaymentBreakdownDto
        {
            PaymentId = payment.Id,
            FamilyId = payment.FamilyId,
            Family = payment.Family,
            Price = payment.Price,
            ProjectTitle = payment.ProjectTitle
        };

        foreach (var a in allocations)
        {
            if (a.InvoiceId.HasValue)
                dto.Invoices.Add(new PaymentBreakdownInvoiceDto
                {
                    InvoiceId = a.InvoiceId.Value,
                    InvoiceNumber = a.InvoiceNumber,
                    Date = a.InvoiceDate,
                    ProjectTitle = a.InvoiceProject,
                    FinalPrice = a.InvoiceFinal,
                    Amount = a.Amount,
                    Kind = a.Kind.ToString()
                });
            else if (a.RefundTransactionId.HasValue)
                dto.Refunds.Add(new PaymentBreakdownRefundDto { Amount = a.Amount, Date = a.RefundDate });
        }

        dto.IsVoided = payment.IsVoided;
        dto.RemainderAmount = payment.IsVoided ? 0 : Math.Max(0, payment.Price - allocations.Sum(a => a.Amount));
        dto.RemainderLabel = payment.ProjectId != null && !payment.RemainderToCredit
            ? "پیش‌پرداخت پروژه"
            : "اعتبار قابل استفاده مشتری";

        return Result<PaymentBreakdownDto>.Ok(dto);
    }
}
