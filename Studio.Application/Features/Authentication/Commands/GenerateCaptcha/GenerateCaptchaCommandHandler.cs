using Studio.Application.Common.Interfaces;
using System.Security.Cryptography;

namespace Studio.Application.Features.Authentication.Commands.GenerateCaptcha;

/// <summary>
/// Issues a single-use, tenant-bound captcha (SEC-A05/SEC-A06). The code comes from <see cref="RandomNumberGenerator"/>
/// (the shared static <c>System.Random</c> was predictable and not thread-safe); drawing is an Infrastructure port.
/// </summary>
public class GenerateCaptchaCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService,
    ICaptchaImageRenderer captchaImageRenderer)
    : IRequestHandler<GenerateCaptchaCommand, Result<GenerateCaptchaDto>>
{
    /// <summary>Lifetime of an unused captcha.</summary>
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(10);

    public async Task<Result<GenerateCaptchaDto>> Handle(GenerateCaptchaCommand request, CancellationToken ct)
    {
        string captchaCode = NewCode();
        string captchaImage = captchaImageRenderer.RenderDataUri(captchaCode);

        var now = DateTime.Now;
        var authKey = new Domain.Entities.AuthKey
        {
            Key = captchaCode,
            Authenticated = false,
            ExpirationTime = now.Add(Lifetime),
            IpAddress = request.IpAddress,
            TenantId = currentTenantService.CurrentTenant?.TenantId ?? 0,
            CreationTime = now,
        };

        uow.AuthKeys.Add(authKey);
        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
            return Result<GenerateCaptchaDto>.Failed(result.Message);

        return Result<GenerateCaptchaDto>.Ok(new GenerateCaptchaDto
        {
            CaptchaId = authKey.Id,
            CaptchaImage = captchaImage
        });
    }

    /// <summary>6 digits, no leading zero, cryptographically random.</summary>
    public static string NewCode() => RandomNumberGenerator.GetInt32(100_000, 1_000_000).ToString();
}
