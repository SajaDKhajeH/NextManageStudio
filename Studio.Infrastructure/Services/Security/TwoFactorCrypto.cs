using Microsoft.AspNetCore.DataProtection;
using OtpNet;
using QRCoder;
using Studio.Application.Common.Interfaces;

namespace Studio.Infrastructure.Services.Security;

/// <inheritdoc cref="ITwoFactorCrypto"/>
public sealed class TwoFactorCrypto(IDataProtectionProvider dataProtection) : ITwoFactorCrypto
{
    // Part of the key derivation: changing it makes every stored secret unreadable.
    private readonly IDataProtector _protector = dataProtection.CreateProtector("Studio.TwoFactor.Secret.v1");

    public string NewSecret() => Base32Encoding.ToString(KeyGeneration.GenerateRandomKey(20)).TrimEnd('=');

    public string Protect(string secret) => _protector.Protect(secret);

    public string Unprotect(string protectedSecret) => _protector.Unprotect(protectedSecret);

    public long? MatchTimeStep(string secret, string code, DateTime utcNow)
        => new Totp(Base32Encoding.ToBytes(secret)).VerifyTotp(utcNow, code, out var step, new VerificationWindow(1, 1))
            ? step
            : null;

    public string SetupUri(string secret, string issuer, string account)
        => $"otpauth://totp/{Uri.EscapeDataString(issuer)}:{Uri.EscapeDataString(account)}" +
           $"?secret={secret}&issuer={Uri.EscapeDataString(issuer)}&digits=6&period=30";

    public string QrImage(string setupUri)
    {
        using var generator = new QRCodeGenerator();
        using var data = generator.CreateQrCode(setupUri, QRCodeGenerator.ECCLevel.M);
        return "data:image/png;base64," + Convert.ToBase64String(new PngByteQRCode(data).GetGraphic(5));
    }
}
