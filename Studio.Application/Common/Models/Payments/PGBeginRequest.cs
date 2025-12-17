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
        public string? PayerMobile { get; set; }
    }
}