using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Entities;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Roles;

/// <summary>Which staff roles the current studio may give: the public ones and those the platform admin activated for it.</summary>
public static class RoleActivation
{
    public const string UnavailableMessage = "یکی از نقش‌های انتخاب‌شده برای مجموعه شما فعال نشده است";

    /// <param name="enabledKeys">The studio's enabled tenant features.</param>
    public static bool IsAvailable(Role role, IReadOnlyCollection<string> enabledKeys)
        => role is { Active: true } && (!role.RequiresActivation || enabledKeys.Contains(TenantFeatureKeys.ForRole(role.Name)));

    public static async Task<bool> IsAvailableAsync(IStudioUnitOfWork uow, Domain.Enums.Roles role, CancellationToken ct)
        => (await AvailableAsync(uow, ct)).Any(x => x.Id == (byte)role);

    /// <summary>The roles the current studio may give, in the order of their ids.</summary>
    public static async Task<List<Role>> AvailableAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        var enabled = await TenantFeatureStore.EnabledKeysAsync(uow, ct);
        return (await uow.Roles.AsNoTracking().Where(x => x.Active).OrderBy(x => x.Id).ToListAsync(ct))
            .Where(x => IsAvailable(x, enabled)).ToList();
    }

    /// <summary>What the platform admin chose for the current studio's project team; a role without a choice is not in it.</summary>
    public static Task<Dictionary<string, bool>> TeamChoicesAsync(IStudioUnitOfWork uow, CancellationToken ct)
        => uow.TenantFeatures.AsNoTracking().Where(x => x.Key.StartsWith(TenantFeatureKeys.TeamPrefix)).ToDictionaryAsync(x => x.Key, x => x.Enabled, ct);

    public static bool IsInTeam(Role role, IReadOnlyDictionary<string, bool> choices)
        => choices.TryGetValue(TenantFeatureKeys.ForTeam(role.Name), out var shown) ? shown : role.IsTeamColumn;

    /// <summary>The columns of the project team in the current studio, in the order of the role ids.</summary>
    public static async Task<List<Role>> TeamAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        var choices = await TeamChoicesAsync(uow, ct);
        return (await AvailableAsync(uow, ct)).Where(x => IsInTeam(x, choices)).ToList();
    }
}
