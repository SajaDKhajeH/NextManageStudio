using Studio.Shared.Extentions;

public class IranianMoney : ValueObject
{
    public static IranianMoney Empty = new IranianMoney(0);
    public decimal Amount { get; private set; }
    public bool IsToman { get; private set; }

    public IranianMoney(decimal amount, bool isToman = true)
    {
        if (amount < 0)
            throw new ArgumentException("مبلغ نمی‌تواند منفی باشد.");

        Amount = amount;
        IsToman = isToman;
    }

    protected override IEnumerable<object> GetEqualityComponents()
    {
        yield return Amount;
        yield return IsToman;
    }

    public static IranianMoney operator +(IranianMoney a, IranianMoney b)
    {
        if (a.IsToman != b.IsToman)
            throw new InvalidOperationException("جمع ریال و تومان به صورت مستقیم مجاز نیست.");

        return new IranianMoney(a.Amount + b.Amount, a.IsToman);
    }

    public IranianMoney ToToman()
    {
        return IsToman ? this : new IranianMoney(Amount / 10, true);
    }

    public IranianMoney ToRial()
    {
        return !IsToman ? this : new IranianMoney(Amount * 10, false);
    }

    public override string ToString() => Amount.ToPersianPrice(IsToman ? "تومان" : "ریال");
}
