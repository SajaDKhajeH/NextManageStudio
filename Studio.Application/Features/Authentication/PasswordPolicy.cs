using Studio.Shared.Extentions;

namespace Studio.Application.Features.Authentication;

/// <summary>
/// The rules for a <b>new</b> staff password (SEC-A08). Never applied at login, so existing passwords keep working.
/// Deliberately no character-mix rules.
/// </summary>
public static class PasswordPolicy
{
    public const int MinLength = 8;
    public const int MaxLength = 64;

    private static readonly HashSet<string> Common = new(StringComparer.OrdinalIgnoreCase)
    {
        "12345678", "123456789", "1234567890", "87654321", "987654321", "12341234", "11223344", "123123123",
        "12344321", "password", "password1", "password123", "passw0rd", "qwerty123", "qwertyui", "qwertyuiop",
        "1q2w3e4r", "1q2w3e4r5t", "q1w2e3r4", "1qaz2wsx", "asdfghjk", "asdfasdf", "abc12345", "abcd1234",
        "abcdefgh", "iloveyou", "admin123", "admin1234", "administrator", "studio123"
    };

    /// <returns>The reason to show the user, or <c>null</c> when the password is acceptable.</returns>
    public static string Check(string password, string userName)
    {
        if (string.IsNullOrWhiteSpace(password) || password.Length < MinLength || password.Length > MaxLength)
            return $"رمز عبور باید بین {MinLength} تا {MaxLength} نویسه باشد";

        if (!string.IsNullOrWhiteSpace(userName)
            && string.Equals(password.Trim(), userName.Trim(), StringComparison.OrdinalIgnoreCase))
            return "رمز عبور نباید با نام کاربری یکسان باشد";

        // «۱۲۳۴۵۶۷۸» is as guessable as "12345678"; a single repeated character is too.
        if (Common.Contains(password.ToEnglishNumber()) || password.Distinct().Count() == 1)
            return "این رمز عبور بسیار رایج است؛ رمز دیگری انتخاب کنید";

        return null;
    }
}
