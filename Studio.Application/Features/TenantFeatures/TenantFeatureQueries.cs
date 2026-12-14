namespace Studio.Application.Features.TenantFeatures;

/// <summary>Whether the current tenant may use one module (guards the module's endpoints).</summary>
public record IsTenantFeatureEnabledQuery(string Key) : IRequest<bool>;

public class IsTenantFeatureEnabledQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<IsTenantFeatureEnabledQuery, bool>
{
    public Task<bool> Handle(IsTenantFeatureEnabledQuery request, CancellationToken ct)
        => TenantFeatureStore.IsEnabledAsync(uow, request.Key, ct);
}

/// <summary>The modules of the current tenant, for the staff menu.</summary>
public record GetEnabledTenantFeaturesQuery : IRequest<List<string>>;

public class GetEnabledTenantFeaturesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetEnabledTenantFeaturesQuery, List<string>>
{
    public Task<List<string>> Handle(GetEnabledTenantFeaturesQuery request, CancellationToken ct)
        => TenantFeatureStore.EnabledKeysAsync(uow, ct);
}

public sealed record TenantFeatureDto(string Key, string Title, string Description, bool Enabled);

/// <summary>The whole catalog with one tenant's state, for the platform admin.</summary>
public record GetTenantFeaturesQuery(int TenantId) : IRequest<Result<List<TenantFeatureDto>>>;

public class GetTenantFeaturesQueryHandler(IStudioUnitOfWork uow)
    : IRequestHandler<GetTenantFeaturesQuery, Result<List<TenantFeatureDto>>>
{
    public async Task<Result<List<TenantFeatureDto>>> Handle(GetTenantFeaturesQuery request, CancellationToken ct)
    {
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result<List<TenantFeatureDto>>.NotFound("مشتری یافت نشد");

        // The request runs on the platform admin's own domain: switch to the chosen tenant.
        uow.UseTenant(request.TenantId);
        var enabled = await TenantFeatureStore.EnabledKeysAsync(uow, ct);

        return Result<List<TenantFeatureDto>>.Ok(TenantFeatureCatalog.All
            .Select(x => new TenantFeatureDto(x.Key, x.Title, x.Description, enabled.Contains(x.Key)))
            .ToList());
    }
}
