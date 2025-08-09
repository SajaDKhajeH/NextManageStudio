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
    public static string ToFinanPrice(this decimal price, string? unit)
    {
        if (price > 0)
            return $"{price.ToString("N0").ToPersianNumber()}{(unit == null ? "" : $" {unit}")} بستانکار";
        else if (price < 0)
            return $"{Math.Abs(price).ToString("N0").ToPersianNumber()}{(unit == null ? "" : $" {unit}")} بدهکار";
        else
            return "تسویه";
    }
    public static string ToFinanPrice(this decimal price)
    {
        return ToFinanPrice(price, null);
    }
}
