using System.Text;
using static System.Runtime.InteropServices.JavaScript.JSType;

namespace Studio.Shared.Extentions;

public static class NumberExtentions
{
    public static string ToEnglishNumber(this string number)
    {
        if (string.IsNullOrEmpty(number))
            return number;
        string chash = number;
        StringBuilder resBuilder = new StringBuilder();
        char ch;
        for (int i = 0; i < chash.Length; i++)
        {
            ch = chash[i];
            if (((int)chash[i]) == 1776) { ch = '0'; }
            if (((int)chash[i]) == 1632) { ch = '0'; }
            if (((int)chash[i]) == 1633) { ch = '1'; }
            if (((int)chash[i]) == 1777) { ch = '1'; }
            if (((int)chash[i]) == 1778) { ch = '2'; }
            if (((int)chash[i]) == 1634) { ch = '2'; }
            if (((int)chash[i]) == 1779) { ch = '3'; }
            if (((int)chash[i]) == 1635) { ch = '3'; }
            if (((int)chash[i]) == 1780) { ch = '4'; }
            if (((int)chash[i]) == 1636) { ch = '4'; }
            if (((int)chash[i]) == 1781) { ch = '5'; }
            if (((int)chash[i]) == 1637) { ch = '5'; }
            if (((int)chash[i]) == 1638) { ch = '6'; }
            if (((int)chash[i]) == 1782) { ch = '6'; }
            if (((int)chash[i]) == 1639) { ch = '7'; }
            if (((int)chash[i]) == 1783) { ch = '7'; }
            if (((int)chash[i]) == 1640) { ch = '8'; }
            if (((int)chash[i]) == 1784) { ch = '8'; }
            if (((int)chash[i]) == 1641) { ch = '9'; }
            if (((int)chash[i]) == 1785) { ch = '9'; }
            resBuilder.Append(ch);
        }
        return resBuilder.ToString();
        //if (string.IsNullOrEmpty(input))
        //    return input;

        //var result = new StringBuilder(input.Length);

        //foreach (var ch in input)
        //{
        //    // Persian digits: ۰–۹ (U+06F0–U+06F9)
        //    if (ch >= '\u06F0' && ch <= '\u06F9')
        //    {
        //        result.Append((char)('0' + (ch - '\u06F0')));
        //    }
        //    // Arabic digits: ٠–٩ (U+0660–U+0669)
        //    else if (ch >= '\u0660' && ch <= '\u0669')
        //    {
        //        result.Append((char)('0' + (ch - '\u0660')));
        //    }
        //    else
        //    {
        //        result.Append(ch);
        //    }
        //}

        //return result.ToString();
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
