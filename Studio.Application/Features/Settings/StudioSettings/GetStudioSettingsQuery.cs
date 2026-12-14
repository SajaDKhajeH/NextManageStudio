using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.Settings.StudioSettings;

/// <summary>Settings.aspx: the current tenant's studio settings and their version.</summary>
public record GetStudioSettingsQuery : IRequest<Result<StudioSettingsEnvelope>>;

public class GetStudioSettingsQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<GetStudioSettingsQuery, Result<StudioSettingsEnvelope>>
{
    public async Task<Result<StudioSettingsEnvelope>> Handle(GetStudioSettingsQuery request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var raw = await StudioSettingsStore.LoadRawAsync(uow, tenantId, ct);
        return Result<StudioSettingsEnvelope>.Ok(new StudioSettingsEnvelope
        {
            Settings = StudioSettingsStore.Map(raw),
            Version = StudioSettingsStore.Version(raw),
            BookingMethods = await StudioSettingsStore.BookingMethodsAsync(uow, tenantId, ct),
            ExecutionTeamOrderItems = await Execution.ExecutionOrder.ItemsAsync(uow, ct),
            Features = await TenantFeatures.TenantFeatureStore.EnabledKeysAsync(uow, ct)
        });
    }
}

/// <summary>Tax percent invoices apply (0 when tax is switched off).</summary>
public record GetEffectiveTaxPercentQuery : IRequest<byte>;

public class GetEffectiveTaxPercentQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService)
    : IRequestHandler<GetEffectiveTaxPercentQuery, byte>
{
    public Task<byte> Handle(GetEffectiveTaxPercentQuery request, CancellationToken ct)
        => StudioSettingsStore.EffectiveTaxPercentAsync(uow, tenantService.CurrentTenant.TenantId, ct);
}

/// <summary>Defaults the staff payment / appointment modals apply when they open.</summary>
public record GetFormDefaultsQuery : IRequest<Result<FormDefaultsDto>>;

public class GetFormDefaultsQueryHandler(IStudioUnitOfWork uow, ICurrentTenantService tenantService, ICurrentUserService currentUser)
    : IRequestHandler<GetFormDefaultsQuery, Result<FormDefaultsDto>>
{
    public async Task<Result<FormDefaultsDto>> Handle(GetFormDefaultsQuery request, CancellationToken ct)
    {
        var tenantId = tenantService.CurrentTenant.TenantId;
        var raw = await StudioSettingsStore.LoadRawAsync(uow, tenantId, ct);
        var defaults = StudioSettingsStore.FormDefaults(raw);
        defaults.BookingMethods = await StudioSettingsStore.BookingMethodsAsync(uow, tenantId, ct);
        defaults.ExecutionTeamV1 = await Execution.ExecutionCapabilities.BuildAsync(uow, raw, currentUser, ct);
        return Result<FormDefaultsDto>.Ok(defaults);
    }
}
