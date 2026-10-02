using System.Text;

namespace Studio.Shared.Extentions;

public static class DateTimeExtentions
{
    public static string ToShamsi(this DateTime miladiDate)
    {
        var pc = new System.Globalization.PersianCalendar();
        StringBuilder dateBuilder = new StringBuilder();
        dateBuilder.Append(pc.GetYear(miladiDate));
        dateBuilder.Append('/');
        dateBuilder.Append(pc.GetMonth(miladiDate).ToString("00"));
        dateBuilder.Append('/');
        dateBuilder.Append(pc.GetDayOfMonth(miladiDate).ToString("00"));
        return dateBuilder.ToString();
    }
    public static string ToShamsiWithTime(this DateTime miladiDate)
    {
        return $"{miladiDate.ToShamsi()}-{miladiDate:HH:mm}";
    }
    /// <summary>
    /// 
    /// </summary>
    /// <param name="time"></param>
    /// <returns>"hh:mm"</returns>
    public static string ToTime(this TimeSpan time)
    {
        return time.ToString().Substring(0, 5);
    }
    public static string ToTime(this TimeSpan? time, string defaultVal = "-")
    {
        if (time == null)
            return defaultVal;

        return time.Value.ToTime();
    }
    public static DateTime ToMiladi(this string shamsiDate)
    {
        var pc = new System.Globalization.PersianCalendar();
        return pc.ToDateTime(
            int.Parse(shamsiDate.Substring(0, 4)),
            int.Parse(shamsiDate.Substring(5, 2)),
            int.Parse(shamsiDate.Substring(8, 2)), 0, 0, 0, 0);
    }
    public static string ToTimeString(this int val)
    {
        try
        {
            if (val == 0)
            {
                return "";
            }

            int num = val / 60;
            int num2 = val % 60;
            return num.ToString().PadLeft(2, '0') + ":" + num2.ToString().PadLeft(2, '0');
        }
        catch (Exception ex)
        {
            return "";
        }
    }
}
