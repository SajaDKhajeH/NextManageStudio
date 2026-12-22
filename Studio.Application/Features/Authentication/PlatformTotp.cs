using System.Collections.Concurrent;
using Studio.Application.Common.Interfaces;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication;

/// <summary>Second factor of a platform account, whose secret lives in server configuration.</summary>
public static class PlatformTotp
{
    // A used code is refused again. In memory: there is one API instance, and a code lives 30-90 seconds.
    private static readonly ConcurrentDictionary<string, long> LastUsedSteps = new(StringComparer.OrdinalIgnoreCase);

    public static bool TryUse(ITwoFactorCrypto crypto, PlatformOptions.Account account, string code, DateTime utcNow)
    {
        var digits = code?.ToEnglishNumber()?.Replace(" ", "");
        if (string.IsNullOrEmpty(digits))
            return false;

        if (crypto.MatchTimeStep(account.TotpSecret.Replace(" ", "").ToUpperInvariant(), digits, utcNow) is not { } step)
            return false;

        while (true)
        {
            if (!LastUsedSteps.TryGetValue(account.UserName, out var last))
            {
                if (LastUsedSteps.TryAdd(account.UserName, step))
                    return true;
            }
            else if (step <= last)
                return false;
            else if (LastUsedSteps.TryUpdate(account.UserName, step, last))
                return true;
        }
    }
}
