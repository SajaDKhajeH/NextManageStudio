namespace Studio.Application.Common.Interfaces;

/// <summary>
/// The short-lived proof, issued after a mobile's code was checked, that this browser may hold and book times for that
/// mobile in that studio. Stateless and signed; it is bound to the studio and the mobile and carries nothing else.
/// </summary>
public interface ISiteSessionTokens
{
    /// <summary>The token and when it stops working.</summary>
    (string Token, DateTime ExpiresUtc) Issue(int tenantId, string mobile);

    /// <summary>The studio and mobile of a valid, unexpired token, or <c>null</c> (forged, altered or expired).</summary>
    (int TenantId, string Mobile)? TryRead(string token);

    /// <summary>Keyed hash of a code, bound to the studio and mobile it was sent to (the code itself is never stored).</summary>
    byte[] HashCode(int tenantId, string mobile, string code);
}
