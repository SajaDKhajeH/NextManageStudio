namespace Studio.Application.Features.ShortUrl.Commands;

public sealed class UrlClickCommand : IRequest<Result<UrlClickDto>>
{
    public string Token { get; set; }
    public ClickInfoDto ClickInfo { get; set; }
}