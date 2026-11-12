namespace Studio.Application.Common.Interfaces;

/// <summary>
/// Single-use captcha check (SEC-A05). <see cref="TryConsumeAsync"/> marks the captcha used with one conditional
/// UPDATE <b>before</b> comparing the code, so a captcha allows exactly one attempt — right or wrong — and cannot be
/// replayed by concurrent requests.
/// </summary>
public interface ICaptchaStore
{
    /// <summary>
    /// <c>true</c> only if the captcha exists in <paramref name="tenantId"/>, is unused and unexpired, and
    /// <paramref name="code"/> matches. Any call that finds a usable captcha consumes it.
    /// </summary>
    Task<bool> TryConsumeAsync(long captchaId, string code, int tenantId, DateTime now, CancellationToken ct);
}
