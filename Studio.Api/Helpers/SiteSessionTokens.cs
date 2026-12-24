using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Studio.Api.Options;
using Studio.Application.Common.Interfaces;

namespace Studio.Api.Helpers;

/// <summary>
/// <see cref="ISiteSessionTokens"/> with HMAC-SHA256. The keys are derived from the JWT secret with a separate label each,
/// so a booking token can never be mistaken for a login token (and the code hash key differs from the token key).
/// Format: <c>base64url(payload).base64url(mac)</c>, payload <c>v1|tenantId|mobile|expiresUnixSeconds</c>.
/// </summary>
public sealed class SiteSessionTokens : ISiteSessionTokens
{
    public static readonly TimeSpan Lifetime = TimeSpan.FromMinutes(30);

    private readonly byte[] _tokenKey;
    private readonly byte[] _codeKey;
    private readonly TimeProvider _time;

    public SiteSessionTokens(IOptions<JwtOptions> options, TimeProvider time)
    {
        var secret = Encoding.UTF8.GetBytes(options.Value.Secret);
        _tokenKey = HMACSHA256.HashData(secret, "studio-site-session-token"u8);
        _codeKey = HMACSHA256.HashData(secret, "studio-site-otp-code"u8);
        _time = time;
    }

    public (string Token, DateTime ExpiresUtc) Issue(int tenantId, string mobile)
    {
        var expires = _time.GetUtcNow().UtcDateTime.Add(Lifetime);
        var payload = Encoding.UTF8.GetBytes($"v1|{tenantId}|{mobile}|{new DateTimeOffset(expires, TimeSpan.Zero).ToUnixTimeSeconds()}");
        return ($"{Base64Url(payload)}.{Base64Url(HMACSHA256.HashData(_tokenKey, payload))}", expires);
    }

    public (int TenantId, string Mobile)? TryRead(string token)
    {
        if (string.IsNullOrEmpty(token) || token.Length > 300)
            return null;
        var parts = token.Split('.');
        if (parts.Length != 2)
            return null;
        try
        {
            var payload = FromBase64Url(parts[0]);
            if (!CryptographicOperations.FixedTimeEquals(HMACSHA256.HashData(_tokenKey, payload), FromBase64Url(parts[1])))
                return null;
            var fields = Encoding.UTF8.GetString(payload).Split('|');
            if (fields.Length != 4 || fields[0] != "v1" || !int.TryParse(fields[1], out var tenantId)
                || !long.TryParse(fields[3], out var expires) || expires <= _time.GetUtcNow().ToUnixTimeSeconds())
                return null;
            return (tenantId, fields[2]);
        }
        catch (FormatException)
        {
            return null;
        }
    }

    public byte[] HashCode(int tenantId, string mobile, string code)
        => HMACSHA256.HashData(_codeKey, Encoding.UTF8.GetBytes($"{tenantId}|{mobile}|{code}"));

    private static string Base64Url(byte[] bytes) => Convert.ToBase64String(bytes).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string text)
    {
        var s = text.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
