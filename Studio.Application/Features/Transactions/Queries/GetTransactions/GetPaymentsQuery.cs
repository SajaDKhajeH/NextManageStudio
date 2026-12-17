using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Transactions.Queries.GetPayments;

public class GetPaymentsQuery : PaginatedRequestBase, IRequest<PaymentListDto>
{
    public long? FamilyId { get; set; }
    public long? PayTypeId { get; set; }
    public string FromDate { get; set; }
    public string ToDate { get; set; }
    /// <summary>Omitted = received only.</summary>
    public PaymentListType? Type { get; set; }
}
