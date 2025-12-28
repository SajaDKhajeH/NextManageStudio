using Studio.Shared.Extentions;

namespace Studio.Domain.ValueObjects;

public class IranianMoney
{
    public bool IsToman { get; private set; }
    public decimal Amount { get; private set; }
    public string CurrencyText => IsToman ? "تومان" : "ریال";
    public string CurrencySymbol => IsToman ? "IRT" : "IRR";
    public IranianMoney(bool isToman)
    {
        IsToman = isToman;
    }
    public IranianMoney(decimal amount, bool isToman) : this(isToman)
    {
        Amount = amount;
    }
    public override string ToString()
    {
        return Amount.ToPersianPrice(CurrencyText);
    }
}