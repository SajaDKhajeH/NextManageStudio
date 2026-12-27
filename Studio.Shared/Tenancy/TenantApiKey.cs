namespace Studio.Shared.Tenancy;

/// <summary>What an endpoint asks of a studio's API key when the key alone is the caller's proof.</summary>
public static class TenantApiKey
{
    public const int MinLength = 32;

    /// <summary>
    /// <c>false</c> for the keys of older studios, <c>0_{domain}_0</c>, which anybody can derive from the panel's address
    /// (SEC-NEW-01), and for hand-written short ones.
    /// </summary>
    public static bool IsUnguessable(string? key)
        => key is { Length: >= MinLength } && !(key.StartsWith("0_", StringComparison.Ordinal) && key.EndsWith("_0", StringComparison.Ordinal));
}
