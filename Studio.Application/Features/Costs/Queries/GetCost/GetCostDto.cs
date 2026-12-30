namespace Studio.Application.Features.Costs.Queries.GetCost;

public class GetCostDto
{
    public string ExpenseTitle { get; set; }
    public string PayFrom { get; set; }
    public long PayFromId { get; set; }
    public decimal Price { get; set; }
    public long ExpenseTypeId { get; set; }
    public long PayTypeId { get; set; }
    public string Date { get; set; }
    public string TrackingCode { get; set; }
    public long? PayToId { get; set; }
    public string Desc { get; set; }
    public long? ProjectId { get; set; }
    public string Project { get; set; }
}