namespace Studio.Application.Features.Authentication;

/// <summary>
/// Resolves the customer (father or mother of a family in the current tenant) for an OTP login — one rule shared by
/// <c>SendCustomerOTP</c> and <c>VerifyOTP</c> (SEC-A05). Deterministic: the father of the oldest matching family wins,
/// then the mother of the oldest matching family, so both commands always resolve the same person.
/// </summary>
public static class CustomerByMobile
{
    public sealed record Customer(long PersonId, int TenantId, string FullName);

    /// <param name="mobile">Already normalized with <c>NormalizeMobile()</c>.</param>
    public static async Task<Customer> FindAsync(IStudioUnitOfWork uow, string mobile, CancellationToken ct)
    {
        if (string.IsNullOrEmpty(mobile))
            return null;

        var father = await uow.Families
            .Where(x => x.FatherId != null && x.Father.Mobile == mobile)
            .OrderBy(x => x.Id)
            .Select(x => new Customer(x.FatherId.Value, x.TenantId, x.Father.FirstName + " " + x.Father.LastName))
            .FirstOrDefaultAsync(ct);
        if (father != null)
            return father;

        return await uow.Families
            .Where(x => x.MotherId != null && x.Mother.Mobile == mobile)
            .OrderBy(x => x.Id)
            .Select(x => new Customer(x.MotherId.Value, x.TenantId, x.Mother.FirstName + " " + x.Mother.LastName))
            .FirstOrDefaultAsync(ct);
    }
}
