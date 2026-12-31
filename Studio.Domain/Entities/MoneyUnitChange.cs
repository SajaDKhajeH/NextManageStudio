namespace Studio.Domain.Entities;

/// <summary>
/// One change of the money unit (toman/rial) of a studio by a platform admin. The change itself never touches an amount; the
/// amounts are converted only on request, once, and only while they are still exactly as they were at the change.
/// </summary>
public class MoneyUnitChange : ITenantOwned // made by a platform admin, who has no user row
{
    public const int AdminMaxLength = 100;

    public long Id { get; set; }
    public int TenantId { get; set; }
    public DateTime ChangedAtUtc { get; set; }
    public string ChangedBy { get; set; }
    public bool ToToman { get; set; }

    /// <summary>A checksum per table right after the change: tells whether something was recorded in the new unit since.</summary>
    public string FingerprintJson { get; set; }

    /// <summary>When the amounts were converted; null = they were left as they were.</summary>
    public DateTime? ConvertedAtUtc { get; set; }
    public string ConvertedBy { get; set; }
    /// <summary>What was converted, as <c>[{"title":"فاکتورها","count":12}]</c>.</summary>
    public string ConvertedJson { get; set; }

    /// <summary>The unit was put back without a conversion, so there is nothing left to convert.</summary>
    public DateTime? UndoneAtUtc { get; set; }
}
