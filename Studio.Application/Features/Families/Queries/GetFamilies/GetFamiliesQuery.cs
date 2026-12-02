using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Families.Queries.GetFamilies;

public class GetFamiliesQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<FamilyDto>>
{
    public string FromDate { get; set; }
    public string ToDate { get; set; }
    public bool Active { get; set; }
    public long? Creator { get; set; }
    public long? HospitalId { get; set; }
    public long? DiscoveryMethod { get; set; }
    /// <summary>Only customers whose ledger balance (Σ debit − credit) is above zero.</summary>
    public bool OnlyDebtors { get; set; }
    /// <summary>Range on the customer's total of non-archived invoices (sum + tax − discount), inclusive.</summary>
    public decimal? MinInvoiceTotal { get; set; }
    public decimal? MaxInvoiceTotal { get; set; }
    /// <summary>Only customers carrying this tag.</summary>
    public long? TagId { get; set; }
}
