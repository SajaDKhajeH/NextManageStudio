using System.Text;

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
    }
}
