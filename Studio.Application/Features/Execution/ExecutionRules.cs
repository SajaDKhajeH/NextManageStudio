using Studio.Domain.Entities.Execution;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Studio.Application.Features.Execution;

public static class ExecutionRules
{
    /// <summary>Iran has no daylight saving since 2022.</summary>
    private static readonly TimeSpan Tehran = TimeSpan.FromMinutes(210);

    public static DateTime ToTehran(DateTime utc) => utc + Tehran;
    public static string Day(DateTime utc) => ToTehran(utc).ToShamsi();
    public static string Moment(DateTime utc) => ToTehran(utc).ToShamsiWithTime();

    /// <summary>Jalali date as yyyy/MM/dd, so that string comparison is date comparison.</summary>
    public static string Normalize(string date)
    {
        var parts = (date ?? "").Trim().Split('/');
        return parts.Length == 3 && parts.All(p => int.TryParse(p, out _))
            ? $"{int.Parse(parts[0]):0000}/{int.Parse(parts[1]):00}/{int.Parse(parts[2]):00}"
            : date?.Trim() ?? "";
    }

    public static bool IsCoreStaff(Domain.Enums.Roles role)
        => role is Domain.Enums.Roles.Admin or Domain.Enums.Roles.Secretary;
}

public sealed record ExecutionOrderItem(string Key, string Title);

/// <summary>The combined column order of the team: legacy staff roles and execution roles, told apart by their key.</summary>
public static partial class ExecutionOrder
{

    // The stored value is compact because Setting.Value holds 255 characters.
    private const int MaxItems = 36;

    [GeneratedRegex("^(legacy|execution):[1-9][0-9]{0,8}$")]
    private static partial Regex Key();

    public static bool IsValid(List<string> order)
        => order.Count <= MaxItems && order.All(x => x != null && Key().IsMatch(x))
           && order.Distinct().Count() == order.Count && string.Join(",", order.Select(Compact)).Length <= 255;

    private static string Compact(string key) => (key.StartsWith('l') ? "l" : "e") + key[(key.IndexOf(':') + 1)..];

    public static string Write(List<string> order) => order.Count == 0 ? null : string.Join(",", order.Select(Compact));

    public static List<string> Read(string stored)
        => (stored ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries)
            .Where(x => x.Length > 1 && x[0] is 'l' or 'e')
            .Select(x => (x[0] == 'l' ? "legacy:" : "execution:") + x[1..])
            .Where(x => Key().IsMatch(x)).Distinct().ToList();

    public static async Task<List<ExecutionOrderItem>> ItemsAsync(IStudioUnitOfWork uow, CancellationToken ct)
    {
        // The team columns of the project form: public roles and those activated for the studio.
        var enabled = await TenantFeatures.TenantFeatureStore.EnabledKeysAsync(uow, ct);
        var legacy = (await uow.Roles.AsNoTracking().Where(x => x.Active && x.IsTeamColumn).OrderBy(x => x.Id)
                .Select(x => new { x.Id, x.Title }).ToListAsync(ct))
            .Where(x => Roles.RoleActivation.IsAvailable((Domain.Enums.Roles)x.Id, enabled));
        var roles = await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).ToListAsync(ct);
        return legacy
            .Select(x => new ExecutionOrderItem($"legacy:{x.Id}", x.Title))
            .Concat(roles.Select(x => new ExecutionOrderItem($"execution:{x.Id}", x.Title)))
            .ToList();
    }
}
