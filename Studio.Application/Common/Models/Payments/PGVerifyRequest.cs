namespace Studio.Application.Common.Models.Payments
{
    public class PGVerifyRequest
    {
        /// <summary>
        /// مبلغ تراکنش (به ریال)
        /// </summary>
        public long Amount { get; set; }

        /// <summary>
        /// Authority / Token برگشتی از درگاه
        /// </summary>
        public string Authority { get; set; }
        /// <summary>
        /// Studio of this payment. When set, the gateway uses it instead of the current HTTP request's studio, so a
        /// background job can verify a payment. <c>null</c> = the request's studio (every existing caller).
        /// </summary>
        public int? TenantId { get; set; }
    }
}