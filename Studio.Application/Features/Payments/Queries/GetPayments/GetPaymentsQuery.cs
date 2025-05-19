using Studio.Shared.Dtos;
using Studio.Shared.Requests;

namespace Studio.Application.Features.Payments.Queries.GetPayments;

public class GetPaymentsQuery : PaginatedRequestBase, IRequest<PaginatedResultDto<PayDto>>
{
    public Guid? FamilyId { get; set; }
    public Guid? PayTypeId { get; set; }
}
