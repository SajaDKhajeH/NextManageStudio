namespace Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;

public class GetAllPaymentsOfProjectQuery : IRequest<List<PaymentsOfProjectDto>>
{
    public long? ProjectId { get; set; }
    public long? ScheduleId { get; set; }
}
