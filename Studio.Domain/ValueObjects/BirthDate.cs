using Studio.Shared.Extentions;

namespace Studio.Domain.ValueObjects
{
    public class BirthDate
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
        public BirthDate(string persianDate)
        {
            if (string.IsNullOrEmpty(persianDate))
                HasDate = false;
            Date = persianDate.ToEnglishNumber();
        }
    }
}
