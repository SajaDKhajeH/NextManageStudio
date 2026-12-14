namespace Studio.Domain.Enums;
/// <summary>
/// بابت
/// </summary>
public enum PayRegards : byte
{
    CustomerPay = 0,
    InvoicePrice = 1,
    InvoiceDiscount = 2,
    ScheduleDeposit = 3,
    /// <summary>
    /// Finance V3: money paid back TO the customer from their free credit (a debit, <c>BedPrice</c>). Its source payments
    /// are recorded as <see cref="Entities.PaymentAllocation"/> rows with <c>RefundTransactionId</c>. Never a receipt.
    /// </summary>
    CreditRefund = 4,
}