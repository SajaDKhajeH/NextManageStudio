using Studio.Domain.Entities.Projects;
using System.Linq.Expressions;

namespace Studio.Domain.Specifications;

public static class FamilySpecifications
{
    public static readonly Expression<Func<Project, bool>> IsIndepted =
        p =>
            p.Family != null &&
            p.Family.Invoices.Any() &&
            p.Family.Invoices.Sum(x => x.SumPrice + x.TaxPrice - x.SumDiscount) -
            p.Family.Payments.Sum(x => (decimal?)x.BesPrice ?? 0) > 0;
}