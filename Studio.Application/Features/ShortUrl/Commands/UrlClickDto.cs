namespace Studio.Application.Features.ShortUrl.Commands;

public class UrlClickDto
{
    public ShortUrlClickData Data { get; set; }
    public string Title { get; set; }
    public string Text { get; set; }
    public string Type { get; set; }
    public decimal Price { get; set; }
    public string PriceUnitText { get; set; }
    public string RedirectUrl { get; set; }
}