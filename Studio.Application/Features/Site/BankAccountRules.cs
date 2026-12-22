using System.Numerics;
using Studio.Domain.Entities;

namespace Studio.Application.Features.Site;

/// <summary>Validation and display of the card number (Luhn) and IBAN (ISO 7064 mod 97) a customer is told to pay to.</summary>
public static class BankAccountRules
{
    public const string OwnerRequired = "نام صاحب حساب را وارد کنید";
    public const string AccountNumberRequired = "شماره کارت یا شماره شبا را وارد کنید";
    public const string InvalidCard = "شماره کارت معتبر نیست";
    public const string InvalidSheba = "شماره شبا معتبر نیست";
    public const string NotABankItem = "فقط حساب‌های «صندوق و بانک» را می‌شود تنظیم کرد";

    /// <summary>Digits as ASCII with spaces, dashes and Persian/Arabic digits cleaned up. Other characters are kept (and fail validation).</summary>
    public static string Clean(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;

        var chars = new List<char>();
        foreach (var c in value.Trim())
        {
            if (c is ' ' or '-' or '\u200c' or '\u200f' or '\u200e')
                continue;
            chars.Add(c is >= '۰' and <= '۹' ? (char)('0' + (c - '۰')) : c is >= '٠' and <= '٩' ? (char)('0' + (c - '٠')) : c);
        }
        return chars.Count == 0 ? null : new string(chars.ToArray());
    }

    public static string NormalizeCard(string value) => Clean(value);

    /// <summary>Upper-case, with the <c>IR</c> prefix added when the customer left it out.</summary>
    public static string NormalizeSheba(string value)
    {
        var cleaned = Clean(value)?.ToUpperInvariant();
        return cleaned is not null && cleaned.Length == 24 && cleaned.All(char.IsAsciiDigit) ? "IR" + cleaned : cleaned;
    }

    public static bool IsValidCard(string card)
    {
        if (card is not { Length: 16 } || !card.All(char.IsAsciiDigit))
            return false;

        var sum = 0;
        for (var i = 0; i < 16; i++)
        {
            var digit = card[15 - i] - '0';
            if (i % 2 == 1)
            {
                digit *= 2;
                if (digit > 9) digit -= 9;
            }
            sum += digit;
        }
        return sum % 10 == 0;
    }

    public static bool IsValidSheba(string sheba)
    {
        if (sheba is not { Length: 26 } || !sheba.StartsWith("IR", StringComparison.Ordinal) || !sheba[2..].All(char.IsAsciiDigit))
            return false;

        // Move "IR" + check digits to the end, letters become numbers (I=18, R=27), and the whole must be 1 mod 97.
        var rearranged = sheba[4..] + "1827" + sheba[2..4];
        return BigInteger.Parse(rearranged) % 97 == 1;
    }

    /// <summary>The two numbers in cleaned form, or the first refusal.</summary>
    public static Result Check(string owner, string card, string sheba)
    {
        if (string.IsNullOrWhiteSpace(owner) || owner.Trim().Length > BankAccountProfile.OwnerMaxLength)
            return Result.Invalid(OwnerRequired);
        if (card is null && sheba is null)
            return Result.Invalid(AccountNumberRequired);
        if (card is not null && !IsValidCard(card))
            return Result.Invalid(InvalidCard);
        if (sheba is not null && !IsValidSheba(sheba))
            return Result.Invalid(InvalidSheba);
        return Result.Ok();
    }

    /// <summary><c>6037 **** **** 1234</c>: enough for the studio to recognise the account.</summary>
    public static string MaskCard(string card)
        => card is { Length: 16 } ? $"{card[..4]} **** **** {card[12..]}" : null;

    /// <summary><c>IR06 **** **** **** **** **01</c></summary>
    public static string MaskSheba(string sheba)
        => sheba is { Length: 26 } ? $"{sheba[..4]} **** **** **** **** **{sheba[24..]}" : null;
}
