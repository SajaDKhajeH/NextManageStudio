using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Transactions.Commands.CreatePayment;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;

namespace Studio.Application.Features.Cheques;

/// <summary>
/// The ledger side of a cheque. A cheque's payment is recorded when it is received (<see cref="BuildPaymentRequest"/> →
/// <see cref="PaymentBuilder"/>, the same builder <c>Pay/Create</c> uses); bouncing or returning it cancels that payment
/// once with a counter-entry (<see cref="ReversePaymentAsync"/>). The reversal is a <b>negative credit</b>
/// (<c>BesPrice = -amount</c>): every "paid so far" sum nets to zero and the debt (Σ <c>BedPrice - BesPrice</c>) is
/// restored, while the original row stays as history.
/// </summary>
public static class ChequePayments
{
    /// <summary>The payment a cheque stands for, dated when the cheque was received (or re-presented).</summary>
    public static CreatePaymentCommand BuildPaymentRequest(Cheque cheque, string date, string time, string description) => new()
    {
        FamilyId = cheque.FamilyId,
        ProjectId = cheque.ProjectId,
        InvoiceId = cheque.InvoiceId,
        ScheduleId = cheque.ScheduleId,
        CashBankId = cheque.CashBankId,
        PayTypeId = cheque.PayTypeId ?? 0,
        Price = cheque.Amount,
        Date = date,
        Time = time,
        TrackingCode = cheque.CheckNumber,
        Desc = description,
        ShortUrlPaymentType = cheque.PaymentPurpose
    };

    public static string ReceiptDescription(Cheque cheque, string extra)
        => $"دریافت چک {cheque.CheckNumber} ({cheque.BankName})"
           + (string.IsNullOrWhiteSpace(extra) ? "" : " - " + extra.Trim());

    /// <summary>Counter-entry of <paramref name="original"/>: same customer / context / account, opposite effect.</summary>
    public static Transaction BuildReversal(Cheque cheque, Transaction original, DateTime now, string reason) => new()
    {
        FamilyId = original.FamilyId,
        InvoiceId = original.InvoiceId,
        ProjectId = original.ProjectId,
        ScheduleId = original.ScheduleId,
        PayTypeId = original.PayTypeId,
        CashBankId = original.CashBankId,
        PayRegard = original.PayRegard,
        PriceUnit = original.PriceUnit,
        TrackingCode = original.TrackingCode,
        BedPrice = 0,
        BesPrice = -original.BesPrice,
        Date = ChequeRules.Today(),
        MiladiDate = now,
        Description = $"برگشت پرداخت چک {cheque.CheckNumber} ({cheque.BankName})"
                      + (string.IsNullOrWhiteSpace(reason) ? "" : " - " + reason.Trim())
    };

    /// <summary>
    /// Reverses the cheque's active payment exactly once (adds the counter-entry to the unit of work, not saved). Returns
    /// <c>Ok(null)</c> without doing anything when there is nothing to reverse — a retry or an already reversed cheque.
    /// Must run inside the cheque's lock (<c>ChequeWrite</c>) so two requests cannot both pass the check.
    /// </summary>
    public static async Task<Result<Transaction>> ReversePaymentAsync(IStudioUnitOfWork uow, Cheque cheque, string reason, CancellationToken ct)
    {
        if (!cheque.HasActivePayment)
            return Result<Transaction>.Ok(null);

        var original = cheque.PaymentTransaction
                       ?? await uow.Transactions.SingleOrDefaultAsync(x => x.Id == cheque.PaymentTransactionId, ct);
        if (original == null)
            return Result<Transaction>.Conflict("پرداخت مرتبط با این چک یافت نشد؛ برگشت پرداخت ممکن نیست");

        var reversal = BuildReversal(cheque, original, DateTime.Now, reason);
        uow.Transactions.Add(reversal);
        cheque.TryReversePayment(reversal);
        return Result<Transaction>.Ok(reversal);
    }
}
