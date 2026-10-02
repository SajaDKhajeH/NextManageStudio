namespace Studio.Application.Features.Authentication.Commands.ValidateCaptcha;

public record ValidateCaptchaCommand(long CaptchaId, string CaptchaCode) : IRequest<Result<bool>>;
