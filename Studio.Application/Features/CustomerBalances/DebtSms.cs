using System.Globalization;
using System.Text.Json;
using System.Text.RegularExpressions;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Shared.Constants;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.CustomerBalances;

/// <summary>Debt-reminder template: the fixed token set of the page, validated and rendered from server data only.</summary>
public static partial class DebtSmsTemplate
{
    public const string CustomerName = "{{اسم مشتری}}";
    public const string DebtAmount = "{{مبلغ بدهی}}";
    public const string FatherName = "{{نام آقا}}";
    public const string MotherName = "{{نام خانم}}";
    public const string StudioName = "{{نام آتلیه}}";
    public const string Currency = "{{واحد پول}}";

    public static readonly string[] Tokens = [CustomerName, DebtAmount, FatherName, MotherName, StudioName, Currency];
    public const int MaxLength = 500;

    [GeneratedRegex(@"\{\{[^{}]*\}\}")]
    private static partial Regex TokenPattern();

    /// <summary>Rejects an empty/too long text, an unknown token and any stray brace.</summary>
    public static Result Validate(string template)
    {
        if (string.IsNullOrWhiteSpace(template))
            return Result.Invalid("متن پیامک را بنویسید");
        if (template.Length > MaxLength)
            return Result.Invalid($"متن پیامک نباید بیش از {MaxLength} نویسه باشد");
        foreach (Match m in TokenPattern().Matches(template))
        {
            if (!Tokens.Contains(m.Value))
                return Result.Invalid($"کلیدواژه‌ی «{m.Value}» معتبر نیست");
        }
        if (TokenPattern().Replace(template, "").Contains('{') || TokenPattern().Replace(template, "").Contains('}'))
            return Result.Invalid("کلیدواژه‌ها باید کامل و به شکل {{...}} باشند");
        return Result.Ok();
    }

    public static bool Uses(string template, string token) => template.Contains(token, StringComparison.Ordinal);

    public static string FormatAmount(decimal amount) => amount.ToString("N0", CultureInfo.InvariantCulture);
}

public sealed class DebtSmsJob
{
    public long FamilyId { get; init; }
    public long PersonId { get; init; }
    public string Mobile { get; init; }
    public decimal Amount { get; init; }
    public string CustomerName { get; init; }
    public string Text { get; init; }

    public string Signature => $"{FamilyId}|{PersonId}|{Mobile}|{Amount}|{CustomerBalanceRules.Hash(Text)}";
}

public sealed class DebtSmsPlan
{
    public List<DebtSmsJob> Jobs { get; } = [];
    public int EligibleCustomerCount => Jobs.Select(j => j.FamilyId).Distinct().Count();
    public int SkippedCustomerCount { get; set; }
    public string Signature => CustomerBalanceRules.Hash(string.Join('\n', Jobs.OrderBy(j => j.FamilyId).ThenBy(j => j.PersonId).Select(j => j.Signature)));
}

/// <summary>
/// Decides who gets the debt SMS now. Only current debtors with a positive net balance; only the parents the user ticked
/// (no fallback to the other parent); a number is used once per family; a number that belongs to more than one family is
/// skipped (it would reveal one family's balance to another). Everything is read from the database at call time.
/// </summary>
public static class DebtSmsPlanner
{
    public static async Task<DebtSmsPlan> PlanAsync(IStudioUnitOfWork uow, int tenantId, IReadOnlyCollection<long> familyIds,
        string template, bool toFather, bool toMother, CancellationToken ct)
    {
        var plan = new DebtSmsPlan();
        var ids = familyIds.Distinct().ToList();

        var debts = await uow.Transactions.AsNoTracking().Where(t => ids.Contains(t.FamilyId))
            .GroupBy(t => t.FamilyId).Select(g => new { FamilyId = g.Key, Net = g.Sum(t => t.BedPrice - t.BesPrice) })
            .Where(x => x.Net > 0).ToDictionaryAsync(x => x.FamilyId, x => x.Net, ct);

        var families = await uow.Families.AsNoTracking().Where(f => debts.Keys.Contains(f.Id))
            .Select(f => new
            {
                f.Id,
                f.Title,
                FatherId = f.FatherId,
                FatherMobile = f.Father == null ? null : f.Father.Mobile,
                FatherName = f.Father == null ? null : f.Father.FirstName + " " + f.Father.LastName,
                MotherId = f.MotherId,
                MotherMobile = f.Mother == null ? null : f.Mother.Mobile,
                MotherName = f.Mother == null ? null : f.Mother.FirstName + " " + f.Mother.LastName
            }).ToListAsync(ct);

        var isToman = await CustomerBalanceReader.IsTomanAsync(uow, tenantId, ct);
        var studio = await uow.Settings.AsNoTracking().Where(x => x.TenantId == tenantId && x.Key == SettingKeys.StudioName)
            .Select(x => x.Value).SingleOrDefaultAsync(ct);

        // Candidate numbers per family (one entry per distinct number).
        var candidates = new List<(long FamilyId, long PersonId, string Mobile)>();
        foreach (var f in families)
        {
            var seen = new HashSet<string>();
            void Add(bool wanted, long? personId, string mobile)
            {
                var m = mobile?.NormalizeMobile();
                if (wanted && personId != null && m != null && seen.Add(m))
                    candidates.Add((f.Id, personId.Value, m));
            }
            Add(toFather, f.FatherId, f.FatherMobile);
            Add(toMother, f.MotherId, f.MotherMobile);
        }

        // A number seen on another family (selected or not) is ambiguous.
        var numbers = candidates.Select(c => c.Mobile).Distinct().ToList();
        var owners = new Dictionary<string, HashSet<long>>();
        if (numbers.Count > 0)
        {
            var found = await uow.Families.AsNoTracking()
                .Where(v => numbers.Contains(v.Father.Mobile) || numbers.Contains(v.Mother.Mobile))
                .Select(v => new { v.Id, FatherMobile = v.Father.Mobile, MotherMobile = v.Mother.Mobile }).ToListAsync(ct);
            foreach (var v in found)
            {
                foreach (var raw in new[] { v.FatherMobile, v.MotherMobile })
                {
                    var m = raw?.NormalizeMobile();
                    if (m == null)
                        continue;
                    if (!owners.TryGetValue(m, out var set))
                        owners[m] = set = [];
                    set.Add(v.Id);
                }
            }
        }

        var currency = CustomerBalanceRules.CurrencyLabel(isToman);
        foreach (var f in families)
        {
            var added = false;
            foreach (var c in candidates.Where(x => x.FamilyId == f.Id))
            {
                if (owners.TryGetValue(c.Mobile, out var set) && set.Any(id => id != f.Id))
                    continue;
                var amount = debts[f.Id];
                var text = template;
                // A token whose value is missing makes the message unsendable (never send a half-filled text).
                var values = new (string Token, string Value)[]
                {
                    (DebtSmsTemplate.CustomerName, f.Title?.Trim()),
                    (DebtSmsTemplate.DebtAmount, DebtSmsTemplate.FormatAmount(amount)),
                    (DebtSmsTemplate.FatherName, f.FatherName?.Trim()),
                    (DebtSmsTemplate.MotherName, f.MotherName?.Trim()),
                    (DebtSmsTemplate.StudioName, studio?.Trim()),
                    (DebtSmsTemplate.Currency, currency)
                };
                if (values.Any(v => DebtSmsTemplate.Uses(template, v.Token) && string.IsNullOrWhiteSpace(v.Value)))
                    continue;
                foreach (var (token, value) in values)
                    text = text.Replace(token, value ?? "");
                plan.Jobs.Add(new DebtSmsJob
                {
                    FamilyId = f.Id,
                    PersonId = c.PersonId,
                    Mobile = c.Mobile,
                    Amount = amount,
                    CustomerName = f.Title,
                    Text = text
                });
                added = true;
            }
            if (!added)
                plan.SkippedCustomerCount++;
        }
        plan.SkippedCustomerCount += ids.Count - families.Count; // creditors, settled, unknown / other tenants
        return plan;
    }
}

public class DebtSmsPreviewDto
{
    public string PreviewToken { get; set; }
    public int EligibleCustomerCount { get; set; }
    public int RecipientCount { get; set; }
    public int SkippedCustomerCount { get; set; }
    public List<DebtSmsSampleDto> Samples { get; set; } = [];
}

public class DebtSmsSampleDto { public string CustomerName { get; set; } public string Text { get; set; } }

public class DebtSmsSendResultDto
{
    public string BatchId { get; set; }
    public int QueuedCount { get; set; }
    public int FailedCount { get; set; }
    public int SkippedCount { get; set; }
}

/// <summary>What a preview pins: the inputs and the exact recipients/texts/amounts it showed.</summary>
public sealed class DebtSmsSnapshot
{
    public long ActorId { get; set; }
    public List<long> FamilyIds { get; set; } = [];
    public string Template { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
    public string Signature { get; set; }
    public int RecipientCount { get; set; }
    public int SkippedCustomerCount { get; set; }
}

public static class DebtSmsJson
{
    public static readonly JsonSerializerOptions Options = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };
}
