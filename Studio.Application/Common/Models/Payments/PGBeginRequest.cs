namespace Studio.Application.Common.Models.Payments
{
    public class PGBeginRequest
    {
        /// <summary>
        /// مبلغ تراکنش (به ریال)
        /// </summary>
        public long Amount { get; set; }

        /// <summary>
        /// شناسه یکتا برای تراکنش (مثلاً Guid یا InvoiceId)
        /// </summary>
        public string OrderId { get; set; }

        /// <summary>
        /// آدرس بازگشت از درگاه
        /// </summary>
        public string CallbackUrl { get; set; }

        /// <summary>
        /// توضیحات پرداخت (برای نمایش در درگاه)
        /// </summary>
        public string Description { get; set; }

        /// <summary>
        /// شماره موبایل پرداخت‌کننده (اختیاری)
        /// </summary>
        public string PayerMobile { get; set; }
        /// <summary>
        /// Studio of this payment. When set, the gateway uses it instead of the current HTTP request's studio, so a
        /// background job can verify a payment. <c>null</c> = the request's studio (every existing caller).
        /// </summary>
        public int? TenantId { get; set; }
    }
}