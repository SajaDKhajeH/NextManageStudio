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
    }
}