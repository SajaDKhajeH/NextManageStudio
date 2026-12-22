using Microsoft.Extensions.Logging;
using Studio.Application.Features.Surveys.Common;
using Studio.Domain.Entities;
using Studio.Shared.Constants;

namespace Studio.Application.Features.TenantFeatures;

/// <summary>A platform admin makes a module available to a tenant, or takes it away.</summary>
public record SetTenantFeatureCommand(int TenantId, string Key, bool Enabled) : IRequest<Result>;

public class SetTenantFeatureCommandHandler(IStudioUnitOfWork uow, ILogger<SetTenantFeatureCommandHandler> logger)
    : IRequestHandler<SetTenantFeatureCommand, Result>
{
    public async Task<Result> Handle(SetTenantFeatureCommand request, CancellationToken ct)
    {
        if (!TenantFeatureCatalog.Contains(request.Key))
            return Result.Invalid("امکان انتخاب‌شده شناخته‌شده نیست");
        if (!await uow.Tenants.AnyAsync(x => x.Id == request.TenantId, ct))
            return Result.NotFound("مشتری یافت نشد");

        uow.UseTenant(request.TenantId);

        // The lock of the tenant's own settings saves, so a studio cannot switch a module on while it is being removed.
        var result = await uow.ExecuteInTransactionAsync(async tct =>
        {
            await uow.AcquireExclusiveLockAsync($"studio-settings:{request.TenantId}", tct);
            return await ApplyAsync(uow, request, tct);
        }, ct);

        if (result.Success)
            logger.LogInformation("Feature {Feature} of tenant {TenantId} was set to {Enabled} by a platform admin",
                request.Key, request.TenantId, request.Enabled);
        return result;
    }

    /// <summary>The write itself; the caller has scoped <paramref name="uow"/> to the tenant and holds its lock.</summary>
    internal static async Task<Result> ApplyAsync(IStudioUnitOfWork uow, SetTenantFeatureCommand request, CancellationToken ct)
    {
        var row = await uow.TenantFeatures.FirstOrDefaultAsync(x => x.Key == request.Key, ct);
        if (row is null)
        {
            row = new TenantFeature { TenantId = request.TenantId, Key = request.Key };
            uow.TenantFeatures.Add(row);
        }
        row.Enabled = request.Enabled;
        row.UpdatedAtUtc = DateTime.UtcNow;

        // Removing the survey also switches it off: pending SMS are cancelled and giving it back never replays a backlog.
        if (!request.Enabled && request.Key == TenantFeatureKeys.Survey
            && await uow.SurveySettings.FirstOrDefaultAsync(ct) is { } setting)
        {
            await SurveyEnabledStore.SetEnabledAsync(uow, setting, false, ct);
        }

        var saved = await uow.SaveChangesAsync(ct);
        return saved.Success ? Result.Ok(request.Enabled ? "امکان فعال شد" : "امکان غیرفعال شد") : saved;
    }
}
