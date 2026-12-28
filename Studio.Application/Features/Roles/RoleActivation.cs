using Studio.Application.Features.TenantFeatures;
using Studio.Domain.Extentions;
using Studio.Shared.Constants;

namespace Studio.Application.Features.Roles;

/// <summary>Which staff roles the current studio may give: the public ones and those the platform admin activated for it.</summary>
public static class RoleActivation
{
    public const string UnavailableMessage = "یکی از نقش‌های انتخاب‌شده برای مجموعه شما فعال نشده است";

    /// <param name="enabledKeys">The studio's enabled tenant features.</param>
    public static bool IsAvailable(Domain.Enums.Roles role, IReadOnlyCollection<string> enabledKeys)
        => Enum.IsDefined(role) && role != Domain.Enums.Roles.Unknown && !role.IsRetired()
           && (!role.RequiresActivation() || enabledKeys.Contains(TenantFeatureKeys.ForRole(role.ToString())));

    public static async Task<bool> IsAvailableAsync(IStudioUnitOfWork uow, Domain.Enums.Roles role, CancellationToken ct)
        => IsAvailable(role, role.RequiresActivation() ? await TenantFeatureStore.EnabledKeysAsync(uow, ct) : []);
}
