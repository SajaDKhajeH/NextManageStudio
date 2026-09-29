namespace Studio.Application.Features.Projects.Commands.SaveCustomerReactions;

public record SaveCustomerReactionsCommand : IRequest<Result>
{
    public long ProjectId { get; set; }
    public List<long> Approved { get; set; } = new();
    public List<RejectedFileDto> Rejected { get; set; } = new();
    public string OverallNote { get; set; }
}

public class RejectedFileDto
{
    public long Id { get; set; }
    public string Reason { get; set; }
}
