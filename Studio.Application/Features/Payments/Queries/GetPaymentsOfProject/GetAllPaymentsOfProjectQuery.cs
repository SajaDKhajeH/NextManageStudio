namespace Studio.Application.Features.Payments.Queries.GetPaymentsOfProject;

public class GetAllPaymentsOfProjectQuery : IRequest<List<PaymentsOfProjectDto>>
{
    public Guid ProjectId { get; set; }
}
