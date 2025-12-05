namespace Studio.Application.Features.ShortUrl.Commands
{
    public class ShortUrlClickData
    {
        public string Type { get; set; }
        public bool? AcceptRulesBeforePay { get; set; }
        public string StudioName { get; set; }
        public string CustomerName { get; set; }
        public string AcceptedTime { get; set; }
        public bool? Accepted { get; set; }
    }
}
