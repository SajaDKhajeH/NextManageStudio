namespace Studio.Application.Features.TenantFeatures;

/// <summary>Which optional modules the current tenant may use (the tenant query filter scopes every read).</summary>
public static class TenantFeatureStore
{
    public const string UnavailableMessage = "این امکان برای مجموعه شما فعال نشده است";

    public static Task<bool> IsEnabledAsync(IStudioUnitOfWork uow, string key, CancellationToken ct)
        => uow.TenantFeatures.AsNoTracking().AnyAsync(x => x.Key == key && x.Enabled, ct);

    public static Task<List<string>> EnabledKeysAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => uow.TenantFeatures.AsNoTracking().Where(x => x.Enabled).Select(x => x.Key).ToListAsync(ct);
}
