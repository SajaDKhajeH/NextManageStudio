using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Authentication.Commands.ValidateCaptcha;

/// <summary>
/// Checks a captcha once (SEC-A05): consumed atomically whether the code is right or wrong, tenant-bound, and the same
/// answer for unknown, used, expired and wrong captchas.
/// </summary>
public class ValidateCaptchaCommandHandler(ICaptchaStore captchaStore, ICurrentTenantService currentTenantService)
    : IRequestHandler<ValidateCaptchaCommand, Result<bool>>
{
    public async Task<Result<bool>> Handle(ValidateCaptchaCommand request, CancellationToken ct)
    {
        var valid = await captchaStore.TryConsumeAsync(
            request.CaptchaId, request.CaptchaCode, currentTenantService.CurrentTenant.TenantId, DateTime.Now, ct);

        return valid
            ? Result<bool>.Ok(true)
            : Result<bool>.Invalid("کد امنیتی نامعتبر یا منقضی شده است. لطفاً کد امنیتی جدید دریافت کنید.");
    }
}
