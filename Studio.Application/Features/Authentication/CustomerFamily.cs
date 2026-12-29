namespace Studio.Application.Features.Authentication;

/// <summary>
/// The family a signed-in customer sees and pays for: the oldest one of which the person is a parent. One rule for the
/// customer panel and its payment, so the debt on the page is the debt that is charged.
/// </summary>
public static class CustomerFamily
{
    public static IQueryable<Domain.Entities.Family> Of(IStudioUnitOfWork uow, long personId)
        => uow.Families.AsNoTracking()
            .Where(x => (x.FatherId != null && x.FatherId == personId) || (x.MotherId != null && x.MotherId == personId))
            .OrderBy(x => x.Id);
}
