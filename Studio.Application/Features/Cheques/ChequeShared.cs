using Studio.Domain.Entities.Cheques;
using Studio.Domain.Enums;
using Studio.Shared.Extentions;
using System.Text.Json;

namespace Studio.Application.Features.Cheques;

/// <summary>Row of ManageCheque.aspx (<c>manage-cheque-v3.js normalizeRow</c>).</summary>
public class ChequeDto
{
    public long Id { get; set; }
    public long FamilyId { get; set; }
    public string FamilyTitle { get; set; }
    public decimal Amount { get; set; }
    public string OwnerName { get; set; }
    public string CheckNumber { get; set; }
    public string BankName { get; set; }
    public string BranchName { get; set; }
    public string DueDate { get; set; }
    /// <summary>Pending | Cleared | Bounced | Returned (the page derives "Overdue").</summary>
    public string Status { get; set; }
    public List<string> AllowedStatuses { get; set; }
    public bool CanEdit { get; set; }
    public bool CanDelete { get; set; }
    public string CreatedAt { get; set; }
    public string CreatedBy { get; set; }
    public long? ProjectId { get; set; }
    public string ProjectCode { get; set; }
    public long? InvoiceId { get; set; }
    public string Description { get; set; }
    public string ClearedDate { get; set; }
    public int Version { get; set; }
}

public class ChequeChangeDto
{
    public string Field { get; set; }
    public string OldValue { get; set; }
    public string NewValue { get; set; }
}

public class ChequeHistoryItemDto
{
    /// <summary>Create | Edit | StatusChange | Delete.</summary>
    public string Action { get; set; }
    public string ActorName { get; set; }
    public string CreatedAt { get; set; }
    public string Note { get; set; }
    public List<ChequeChangeDto> Changes { get; set; } = new();
}

public class ChequeHistoryDto
{
    public List<ChequeHistoryItemDto> Items { get; set; } = new();
}

/// <summary>Common rules for the cheque use cases.</summary>
public static class ChequeRules
{
    public const string NotFoundMessage = "چک یافت نشد";
    public const string VersionConflictMessage = "این چک در این فاصله توسط کاربر دیگری تغییر کرده است. فهرست را بارگذاری مجدد کنید.";
    public const int MaxChequesPerBatch = 24;
    public const decimal MaxAmount = 1_000_000_000_000m;

    private static readonly JsonSerializerOptions Json = new() { PropertyNamingPolicy = JsonNamingPolicy.CamelCase };

    /// <summary>Lock + version check shared by every write, so two editors cannot both act on one read.</summary>
    public static string LockKey(int tenantId, long chequeId) => $"cheque:{tenantId}:{chequeId}";

    public static string StatusName(ChequeStatuses s) => s.ToString();

    public static bool TryParseStatus(string value, out ChequeStatuses status)
        => Enum.TryParse(value, ignoreCase: false, out status) && Enum.IsDefined(status);

    /// <summary>Canonical <c>yyyy/MM/dd</c> for a valid Shamsi date, else null.</summary>
    public static string NormalizeDate(string value)
    {
        if (string.IsNullOrWhiteSpace(value))
            return null;
        var parts = value.Trim().ToEnglishNumber().Replace('-', '/').Replace('.', '/').Split('/');
        if (parts.Length != 3 || parts[0].Length != 4 || parts.Any(p => p.Length == 0 || !p.All(char.IsAsciiDigit)))
            return null;
        // Zero-padded yyyy/MM/dd, so due dates sort and compare as text; validity via the Miladi round-trip.
        var padded = $"{parts[0]}/{parts[1].PadLeft(2, '0')}/{parts[2].PadLeft(2, '0')}";
        var date = new Domain.ValueObjects.PersianDate(padded);
        return date.IsValidDate ? date.MiladiDate.Value.ToShamsi() : null;
    }

    public static string Today() => DateTime.Now.ToShamsi();

    /// <summary>Editable fields as text, for the field-by-field history diff.</summary>
    public static Dictionary<string, string> Snapshot(Cheque c) => new()
    {
        ["amount"] = c.Amount.ToString("0"),
        ["ownerName"] = c.OwnerName,
        ["checkNumber"] = c.CheckNumber,
        ["bankName"] = c.BankName,
        ["branchName"] = c.BranchName,
        ["dueDate"] = c.DueDate,
        ["description"] = c.Description,
        ["status"] = StatusName(c.Status)
    };

    public static List<ChequeChangeDto> Diff(IReadOnlyDictionary<string, string> before, IReadOnlyDictionary<string, string> after)
        => after
            .Where(kv => !string.Equals(before.TryGetValue(kv.Key, out var old) ? old ?? "" : "", kv.Value ?? "", StringComparison.Ordinal))
            .Select(kv => new ChequeChangeDto { Field = kv.Key, OldValue = before.TryGetValue(kv.Key, out var old) ? old : null, NewValue = kv.Value })
            .ToList();

    public static ChequeHistory History(Cheque cheque, ChequeHistoryActions action, string note, List<ChequeChangeDto> changes) => new()
    {
        Cheque = cheque,
        TenantId = cheque.TenantId,
        Action = action,
        Note = string.IsNullOrWhiteSpace(note) ? null : note.Trim(),
        ChangesJson = changes == null || changes.Count == 0 ? null : JsonSerializer.Serialize(changes, Json)
    };

    public static List<ChequeChangeDto> ReadChanges(string json)
    {
        if (string.IsNullOrWhiteSpace(json))
            return new();
        try
        {
            return JsonSerializer.Deserialize<List<ChequeChangeDto>>(json, Json) ?? new();
        }
        catch (JsonException)
        {
            return new();
        }
    }
}
