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
    public bool HasDate { get; private set; }
    public PersianDate(string persianDate)
    {
        HasDate = !string.IsNullOrEmpty(persianDate);
        Date = persianDate.ToEnglishNumber();
    }
}
