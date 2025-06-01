namespace Studio.Shared.Extentions;

public static class PriceExtentions
{
    public static string ToPersianPrice(this decimal price, string unit = "")
    {
        var p = price.ToString("N0").ToPersianNumber();
        if (!string.IsNullOrEmpty(unit))
        {
            p = $"{p} {unit}";
        }
        return p;
    }
}
