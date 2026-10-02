namespace Studio.Application.Features.Transactions.Queries.GetPaymentsOfProject;

public class PaymentsOfProjectDto
{
    public long Id { get; set; }
    public decimal Price { get; set; }
    public string Bank { get; set; }
    public string PayType { get; set; }
    public string TrackingCode { get; set; }
    public string DateTime { get; set; }
    public string Creator { get; set; }
}
