namespace Studio.Shared.Extentions;

public static class PhoneExtentions
{
    public static bool IsValidMobile(this string mobile)
    {
        if (string.IsNullOrEmpty(mobile))
            return false;
        if (mobile.StartsWith("09") && mobile.Length == 11)
            return true;
        return false;
    }
}
