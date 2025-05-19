namespace Studio.Application.Features.Payments.Queries.GetPayments;

public class PayDto
{
    public Guid Id { get; set; }
    public string Family { get; set; }
    public decimal Price { get; set; }
    public string PayType { get; set; }
    public string TrackingCode { get; set; }
    public string FundAndBank { get; set; }
    public string Desc { get; set; }
    public string CreatedBy { get; set; }
    public string CreationTime { get; set; }
}
