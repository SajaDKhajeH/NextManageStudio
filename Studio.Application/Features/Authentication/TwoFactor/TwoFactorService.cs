using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication.Sessions;
using Studio.Domain.Entities;
using Studio.Shared.Extentions;
using System.Security.Cryptography;

namespace Studio.Application.Features.Authentication.TwoFactor;

using Roles = Studio.Domain.Enums.Roles; // Features.Roles (namespace) would shadow the enum

/// <param name="Required">A code (or the forced setup) stands between this sign-in and its session.</param>
/// <param name="SetupRequired">Mandatory, and the grace period passed without a second factor.</param>
/// <param name="GraceDaysLeft">Set while it is mandatory and still has to be set up.</param>
public readonly record struct SecondFactorDemand(bool Required, bool SetupRequired = false, int? GraceDaysLeft = null);

public class TwoFactorSetupDto
{
    public string SecretKey { get; set; }
    public string SetupUri { get; set; }
    public string QrImage { get; set; }
}

/// <param name="Allowed">False while paused: the code must not be checked.</param>
/// <param name="Pauses">This guess used up the limit: when it is wrong, the account is now paused.</param>
public readonly record struct SecondFactorGuess(bool Allowed, bool Pauses);

/// <summary>The rules of the second factor shared by sign-in and the account-security actions.</summary>
public sealed class TwoFactorService(
    ITwoFactorStore store,
    ITwoFactorCrypto crypto,
    ILoginThrottleStore throttle,
    ICurrentTenantService tenantService,
    StaffSessionIssuer sessions,
    IOptionsMonitor<TwoFactorOptions> options,
    TimeProvider timeProvider,
    IOptions<DemoOptions> demo)
{
    public const int RecoveryCodeCount = 10;
    public const string BlockedMessage = "تعداد تلاش‌های ناموفق زیاد است. کمی بعد دوباره امتحان کنید.";
    public const string WrongCodeMessage = "کد واردشده درست نیست";

    // No 0/O, 1/I/L: the codes are copied by hand.
    private const string RecoveryAlphabet = "23456789ABCDEFGHJKMNPQRSTUVWXYZ";

    /// <summary>Never in the demo: a visitor could lock the shared accounts, and an Admin would be forced to set it up.</summary>
    public bool Enabled => options.CurrentValue.Enabled && sessions.Enabled && !demo.Value.Enabled;

    private DateTime UtcNow => timeProvider.GetUtcNow().UtcDateTime;

    private int TenantId => tenantService.CurrentTenant.TenantId;

    /// <summary>The user must have a second factor: an Admin, while the studio's server demands it of Admins.</summary>
    public async Task<bool> IsMandatoryAsync(long userId, CancellationToken ct)
        => options.CurrentValue.MandatoryForAdmin && await store.HoldsActiveRoleAsync(userId, (byte)Roles.Admin, ct);

    /// <summary>What a right password still needs. May track the start of an Admin's grace period; the caller saves.</summary>
    public async Task<SecondFactorDemand> EvaluateAsync(long userId, string passwordHash, string deviceToken,
        CancellationToken ct)
    {
        if (!Enabled)
            return default;

        var now = UtcNow;
        var row = await store.FindAsync(userId, ct);
        if (row?.Secret != null)
        {
            var trusted = !string.IsNullOrEmpty(deviceToken) && await store.IsTrustedDeviceAsync(
                userId, SessionSecrets.Hash(deviceToken), SessionSecrets.Hash(passwordHash ?? string.Empty), now, ct);
            return new SecondFactorDemand(!trusted);
        }

        if (!await IsMandatoryAsync(userId, ct))
            return default;

        if (row == null)
        {
            row = new UserTwoFactor { UserId = userId };
            store.Add(row);
        }
        row.GraceStartedUtc ??= now;

        var left = row.GraceStartedUtc.Value.AddDays(options.CurrentValue.AdminGraceDays) - now;
        return left <= TimeSpan.Zero
            ? new SecondFactorDemand(true, SetupRequired: true)
            : new SecondFactorDemand(false, GraceDaysLeft: (int)Math.Ceiling(left.TotalDays));
    }

    /// <summary>
    /// Counts a guess of this user <b>before</b> it is checked, across sign-ins, so a known password does not buy
    /// unlimited codes.
    /// </summary>
    public async Task<SecondFactorGuess> RegisterGuessAsync(long userId, CancellationToken ct)
    {
        var settings = options.CurrentValue;
        var limits = new LoginThrottleOptions
        {
            CaptchaAfter = settings.BlockAfter / 2,
            BlockAfter = settings.BlockAfter,
            BlockMinutes = settings.BlockMinutes
        };
        var attempt = await throttle.RegisterAttemptAsync(TenantId, GuessKey(userId), captchaPassed: true, limits, UtcNow, ct);
        var allowed = attempt.Status == LoginAttemptStatus.Granted;
        return new SecondFactorGuess(allowed, allowed && attempt.Attempts >= settings.BlockAfter);
    }

    public Task ForgetGuessesAsync(long userId, CancellationToken ct) => throttle.ResetAsync(TenantId, GuessKey(userId), ct);

    // The control character keeps it apart from every user name (LoginThrottleKey strips those).
    private static string GuessKey(long userId) => $"\u00012FA:{userId}";

    /// <summary>Accepts a current TOTP code or an unused backup code, once.</summary>
    public async Task<bool> TryUseCodeAsync(UserTwoFactor row, string code, CancellationToken ct)
    {
        var normalized = Normalize(code);
        if (row?.Secret == null || normalized.Length == 0)
            return false;

        if (normalized.Length == 6 && normalized.All(char.IsAsciiDigit))
        {
            var step = crypto.MatchTimeStep(crypto.Unprotect(row.Secret), normalized, UtcNow);
            return step != null && await store.TryUseTimeStepAsync(row.Id, step.Value, ct);
        }

        return await store.TryUseRecoveryCodeAsync(row.UserId, SessionSecrets.Hash(normalized), UtcNow, ct);
    }

    /// <summary>Tracks a new, unconfirmed secret; the caller saves.</summary>
    public async Task<TwoFactorSetupDto> BeginSetupAsync(long userId, string userName, CancellationToken ct)
    {
        var row = await store.FindAsync(userId, ct);
        if (row == null)
        {
            row = new UserTwoFactor { UserId = userId };
            store.Add(row);
        }

        var secret = crypto.NewSecret();
        row.PendingSecret = crypto.Protect(secret);

        var host = Uri.TryCreate(tenantService.CurrentTenant.Domain, UriKind.Absolute, out var origin) ? origin.Host : null;
        var issuer = $"{options.CurrentValue.Issuer} {host}".Trim();
        var uri = crypto.SetupUri(secret, issuer, userName);
        return new TwoFactorSetupDto { SecretKey = secret, SetupUri = uri, QrImage = crypto.QrImage(uri) };
    }

    /// <summary>
    /// Turns the pending secret on when the code matches it, with fresh backup codes and no trusted device; the caller
    /// saves. Null when the code is wrong.
    /// </summary>
    public async Task<List<string>> TryConfirmSetupAsync(UserTwoFactor row, string code, CancellationToken ct)
    {
        if (row?.PendingSecret == null)
            return null;

        var now = UtcNow;
        var step = crypto.MatchTimeStep(crypto.Unprotect(row.PendingSecret), Normalize(code), now);
        if (step == null)
            return null;

        row.Secret = row.PendingSecret;
        row.PendingSecret = null;
        row.EnabledUtc = now;
        row.LastUsedTimeStep = step;
        await store.StageForgetDevicesAsync(row.UserId, ct);
        return await StageNewRecoveryCodesAsync(row.UserId, ct);
    }

    /// <summary>The codes are returned here and nowhere else.</summary>
    public async Task<List<string>> StageNewRecoveryCodesAsync(long userId, CancellationToken ct)
    {
        var codes = Enumerable.Range(0, RecoveryCodeCount)
            .Select(_ => new string(RandomNumberGenerator.GetItems<char>(RecoveryAlphabet, 10)))
            .ToList();
        await store.StageReplaceRecoveryCodesAsync(userId, codes.Select(SessionSecrets.Hash).ToList(), ct);
        return codes.Select(x => $"{x[..5]}-{x[5..]}").ToList();
    }

    /// <summary>Turns it off for the user and drops codes and devices; the caller saves. An Admin's grace date stays.</summary>
    public async Task StageRemoveAsync(long userId, CancellationToken ct)
    {
        var row = await store.FindAsync(userId, ct);
        if (row != null)
            (row.Secret, row.PendingSecret, row.EnabledUtc, row.LastUsedTimeStep) = (null, null, null, null);
        await store.StageReplaceRecoveryCodesAsync(userId, [], ct);
        await store.StageForgetDevicesAsync(userId, ct);
    }

    /// <summary>Tracks a device that skips the code; the caller saves. Returns the value the browser keeps.</summary>
    public string TrustDevice(long userId, string passwordHash)
    {
        var token = SessionSecrets.New();
        var now = UtcNow;
        store.Add(new TrustedDevice
        {
            UserId = userId,
            TokenHash = SessionSecrets.Hash(token),
            PasswordStamp = SessionSecrets.Hash(passwordHash ?? string.Empty),
            CreatedUtc = now,
            ExpiresUtc = now.AddDays(options.CurrentValue.TrustedDeviceDays)
        });
        return token;
    }

    /// <summary>Persian digits, spaces, dashes and letter case do not matter.</summary>
    private static string Normalize(string code)
        => new((code.ToEnglishNumber() ?? string.Empty).Where(char.IsAsciiLetterOrDigit).Select(char.ToUpperInvariant).ToArray());
}
