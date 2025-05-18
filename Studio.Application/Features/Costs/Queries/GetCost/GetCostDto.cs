namespace Studio.Application.Features.Costs.Queries.GetCost;

public class GetCostDto
{
    public string ExpenseTitle { get; set; }
    public string PayFrom { get; set; }
    public Guid PayFromId { get; set; }
    public decimal Price { get; set; }
    public Guid ExpenseTypeId { get; set; }
    public Guid PayTypeId { get; set; }
    public string Date { get; set; }
    public string TrackingCode { get; set; }
    public Guid? PayToId { get; set; }
    public string Desc { get; set; }
}