using System.Security.Cryptography;
using System.Text;
using Microsoft.Extensions.Options;
using Studio.Application.Features.Surveys.Runtime;

namespace Studio.Infrastructure.Services.Surveys;

public sealed class SurveyTokenService : ISurveyTokenService
{
    private readonly byte[] _key;

    public SurveyTokenService(IOptions<SurveyOptions> options)
    {
        var secret = options.Value.TokenKey;
        if (!string.IsNullOrWhiteSpace(secret))
            _key = HKDF.DeriveKey(HashAlgorithmName.SHA256, Encoding.UTF8.GetBytes(secret), 32, info: Encoding.ASCII.GetBytes("studio-survey-token-v1"));
    }

    public bool IsAvailable => _key is not null;

    public SurveyToken Create()
    {
        var token = Base64Url(RandomNumberGenerator.GetBytes(32)); // 256 bits
        return new SurveyToken(token, Hash(token), Protect(token));
    }

    public string Hash(string token) => Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(token))).ToLowerInvariant();

    private string Protect(string token)
    {
        var nonce = RandomNumberGenerator.GetBytes(12);
        var plain = Encoding.UTF8.GetBytes(token);
        var cipher = new byte[plain.Length];
        var tag = new byte[16];
        using var gcm = new AesGcm(_key, 16);
        gcm.Encrypt(nonce, plain, cipher, tag);
        return Base64Url([.. nonce, .. tag, .. cipher]);
    }

    public string Reveal(string protectedToken)
    {
        var all = FromBase64Url(protectedToken);
        var nonce = all[..12];
        var tag = all[12..28];
        var cipher = all[28..];
        var plain = new byte[cipher.Length];
        using var gcm = new AesGcm(_key, 16);
        gcm.Decrypt(nonce, cipher, tag, plain);
        return Encoding.UTF8.GetString(plain);
    }

    private static string Base64Url(byte[] b) => Convert.ToBase64String(b).TrimEnd('=').Replace('+', '-').Replace('/', '_');

    private static byte[] FromBase64Url(string s)
    {
        s = s.Replace('-', '+').Replace('_', '/');
        return Convert.FromBase64String(s.PadRight(s.Length + (4 - s.Length % 4) % 4, '='));
    }
}
