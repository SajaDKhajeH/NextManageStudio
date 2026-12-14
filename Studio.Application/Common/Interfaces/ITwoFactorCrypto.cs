namespace Studio.Application.Common.Interfaces;

/// <summary>TOTP (RFC 6238, 6 digits, 30 s) and the encryption of its secrets.</summary>
public interface ITwoFactorCrypto
{
    /// <summary>A new random secret, Base32.</summary>
    string NewSecret();

    string Protect(string secret);
    string Unprotect(string protectedSecret);

    /// <summary>The time step the code belongs to (one step of clock drift either way); null when it matches none.</summary>
    long? MatchTimeStep(string secret, string code, DateTime utcNow);

    string SetupUri(string secret, string issuer, string account);

    /// <summary>The URI as a QR code, <c>data:image/png;base64,…</c>.</summary>
    string QrImage(string setupUri);
}
