namespace Studio.Application.Features.Authentication.Commands.GenerateCaptcha;

public record GenerateCaptchaCommand(string IpAddress) : IRequest<Result<GenerateCaptchaDto>>;

public class GenerateCaptchaDto
{
    public long CaptchaId { get; set; }
    public string CaptchaImage { get; set; }
}
