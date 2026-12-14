using Studio.Domain.Entities.Execution;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;
using System.Globalization;
using System.Text.RegularExpressions;

namespace Studio.Application.Features.Execution;

public static class ExecutionRules
{
    public const string ForbiddenMessage = "مجوز تغییر مسئولیت‌های اجرایی را ندارید";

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

    public static List<long> Ids(string csv)
        => (csv ?? "").Split(',', StringSplitOptions.RemoveEmptyEntries | StringSplitOptions.TrimEntries)
            .Select(x => long.TryParse(x, NumberStyles.None, CultureInfo.InvariantCulture, out var id) ? id : 0)
            .Where(x => x > 0).Distinct().ToList();

    public static string Csv(IEnumerable<long> ids)
    {
        var list = (ids ?? []).Where(x => x > 0).Distinct().Order().ToList();
        return list.Count == 0 ? null : string.Join(",", list);
    }

    /// <summary>Empty filter = every type; otherwise any of the project's types is enough.</summary>
    public static bool Applies(string typeCsv, IReadOnlyCollection<long> projectTypeIds)
    {
        var filter = Ids(typeCsv);
        return filter.Count == 0 || filter.Any(projectTypeIds.Contains);
    }

    public static bool IsCoreStaff(Domain.Enums.Roles role)
        => role is Domain.Enums.Roles.Admin or Domain.Enums.Roles.Secretary;
}

public sealed record ExecutionOrderItem(string Key, string Title);

/// <summary>The combined column order of the team: legacy staff roles and execution roles, told apart by their key.</summary>
public static partial class ExecutionOrder
{
    /// <summary>The team columns of the project form (project-registration.js <c>TeamRoleInfo</c>).</summary>
    private static readonly Domain.Enums.Roles[] LegacyColumns =
    [
        Domain.Enums.Roles.Photographer, Domain.Enums.Roles.Videographer, Domain.Enums.Roles.Secretary,
        Domain.Enums.Roles.Helishot, Domain.Enums.Roles.Crane
    ];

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
        var ids = LegacyColumns.Select(x => (byte)x).ToList();
        var legacy = await uow.Roles.AsNoTracking().Where(x => ids.Contains(x.Id)).Select(x => new { x.Id, x.Title }).ToListAsync(ct);
        var roles = await uow.ExecutionRoles.AsNoTracking().OrderBy(x => x.DisplayOrder).ThenBy(x => x.Id).ToListAsync(ct);
        return LegacyColumns
            .SelectMany(id => legacy.Where(x => x.Id == (byte)id))
            .Select(x => new ExecutionOrderItem($"legacy:{x.Id}", x.Title))
            .Concat(roles.Select(x => new ExecutionOrderItem($"execution:{x.Id}", x.Title)))
            .ToList();
    }

    /// <summary>Stored order with the columns it does not know appended; an empty one follows the legacy team order.</summary>
    public static List<string> Effective(List<string> stored, IEnumerable<long> legacyOrder, IReadOnlyList<ExecutionOrderItem> items)
    {
        var basis = stored.Count > 0 ? stored : legacyOrder.Select(x => $"legacy:{x}").ToList();
        return basis.Concat(items.Select(x => x.Key)).Distinct().ToList();
    }
}
