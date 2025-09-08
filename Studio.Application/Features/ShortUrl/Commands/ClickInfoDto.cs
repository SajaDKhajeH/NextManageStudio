namespace Studio.Application.Features.ShortUrl.Commands;

public class ClickInfoDto
{
    public string UserAgent { get; set; }
    public string Referrer { get; set; }
    public string IPAddress { get; set; }
}
