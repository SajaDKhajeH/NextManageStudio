namespace Studio.Application.Features.Costs.Queries.GetCosts;

public class CostDto
{
    public long Id { get; set; }
    public string PayFrom { get; set; }
    public string Date { get; set; }
    public string ExpenseType { get; set; }
    public decimal Price { get; set; }
    public string PayType { get; set; }
    public string TrackingCode { get; set; }
    public string PayTo { get; set; }
    public string CreatedBy { get; set; }
    public string CreationTime { get; set; }
    public long? ProjectId { get; set; }
    /// <summary>Customer and code of the project, when the expense belongs to one.</summary>
    public string Project { get; set; }
}