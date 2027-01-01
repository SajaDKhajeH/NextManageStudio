namespace Studio.Application.Features.Transactions.Queries.GetPayments;

public class PayDto
{
    public long Id { get; set; }
    public long FamilyId { get; set; }
    public string Family { get; set; }
    public decimal Price { get; set; }
    public string PayType { get; set; }
    public string TrackingCode { get; set; }
    public string FundAndBank { get; set; }
    public string Desc { get; set; }
    public string CreatedBy { get; set; }
    public string CreationTime { get; set; }
    public string DateTime { get; set; }
    /// <summary><c>Received</c> or <c>Refund</c>.</summary>
    public string Kind { get; set; }
    /// <summary>Positive = money into the studio, negative = out. <see cref="Price"/> is the raw ledger value.</summary>
    public decimal SignedAmount { get; set; }
    public bool IsVoided { get; set; }
    /// <summary>The reversal row of a voided payment / refund or of a bounced cheque.</summary>
    public bool IsReversal { get; set; }
}
