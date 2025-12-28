using System.Text;

namespace Studio.Shared.Extentions;

public static class NumberExtentions
{
    public static string ToEnglishNumber(this string input)
    {
        if (string.IsNullOrEmpty(input))
            return input;

        var result = new StringBuilder(input.Length);

        foreach (var ch in input)
        {
            // Persian digits: ۰–۹ (U+06F0–U+06F9)
            if (ch >= '\u06F0' && ch <= '\u06F9')
            {
                result.Append((char)('0' + (ch - '\u06F0')));
            }
            // Arabic digits: ٠–٩ (U+0660–U+0669)
            else if (ch >= '\u0660' && ch <= '\u0669')
            {
                result.Append((char)('0' + (ch - '\u0660')));
            }
            else
            {
                result.Append(ch);
            }
        }

        return result.ToString();
    }

    private static readonly string[] pn = { "۰", "۱", "۲", "۳", "۴", "۵", "۶", "۷", "۸", "۹" };
    private static readonly string[] en = { "0", "1", "2", "3", "4", "5", "6", "7", "8", "9" };
    public static string ToPersianNumber(this string strNum)
    {
        try
        {
            string text = strNum;
            for (int i = 0; i < 10; i++)
            {
                text = text.Replace(en[i], pn[i]);
            }

            return text;
        }
        catch
        {
            return strNum;
        }
    }

    public static int GetDecimalPlaces(this decimal value)
    {
        int[] bits = decimal.GetBits(value);
        // The scale (number of decimal digits) is stored in bits[3], bits 16–23
        return (bits[3] >> 16) & 0x7F;
    }
}
