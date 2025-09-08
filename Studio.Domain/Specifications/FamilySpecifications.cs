using System.Linq.Expressions;

namespace Studio.Domain.Specifications;

public static class FamilySpecifications
{
    public static readonly Expression<Func<Family, bool>> IsIndepted =
    f =>
        f.Invoices.Any() &&
        f.Invoices.Sum(x => x.SumPrice + x.TaxPrice - x.SumDiscount) -
        f.Transactions.Sum(x => (decimal?)x.BesPrice ?? 0) > 0;
}