using Studio.Shared.Dtos;

namespace Studio.Application.Features.Transactions.Queries.GetPayments;

/// <summary>A page of the payments list plus the totals of every row matching the filters (not only this page).</summary>
public class PaymentListDto : PaginatedResultDto<PayDto>
{
    public decimal TotalReceived { get; set; }
    public decimal TotalRefunded { get; set; }
    /// <summary><see cref="TotalReceived"/> − <see cref="TotalRefunded"/>.</summary>
    public decimal TotalNet => TotalReceived - TotalRefunded;
}
