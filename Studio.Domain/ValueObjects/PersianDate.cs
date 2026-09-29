using Studio.Shared.Extentions;

namespace Studio.Domain.ValueObjects;

public class PersianDate
{
    public string Date { get; private set; }
    public DateTime? MiladiDate
    {
        get
        {
            if (string.IsNullOrWhiteSpace(Date))
                return null;
            return Date.ToMiladi();
        }
    }
    public DateOnly MiladiDateOnly
    {
        get
        {
            return DateOnly.FromDateTime(Date.ToMiladi());
        }
    }
    public bool IsValidDate
    {
        get
        {
            DateTime? d = null;
            try
            {
                d = MiladiDate;
            }
            catch
            {
                d = null;
            }
            return d != null;
        }
    }
    public bool HasDate { get; private set; }
    public PersianDate(string persianDate)
    {
        HasDate = !string.IsNullOrEmpty(persianDate);
        if (HasDate)
        {
            Date = persianDate.ToEnglishNumber();
        }
    }
}
