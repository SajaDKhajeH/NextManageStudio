using System.Globalization;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Authentication;

public static class LoginThrottleKey
{
    /// <summary>
    /// Folds spellings that reach the same account: case, surrounding space, and the invisible characters some SQL
    /// collations ignore when comparing. Pass the stored user name when the account exists.
    /// </summary>
    public static string For(string userName)
    {
        var visible = userName.Where(c => char.GetUnicodeCategory(c) is not (UnicodeCategory.Control or UnicodeCategory.Format));
        var key = new string(visible.ToArray()).Trim().ToUpperInvariant();
        return key.Length <= LoginThrottle.UserNameKeyMaxLength ? key : key[..LoginThrottle.UserNameKeyMaxLength];
    }
}
