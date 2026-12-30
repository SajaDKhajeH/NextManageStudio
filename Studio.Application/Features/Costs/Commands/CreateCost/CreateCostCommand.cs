namespace Studio.Application.Features.Costs.Commands.CreateCost;

public class CreateCostCommand : IRequest<Result<long>>
{
    public long PayFromId { get; set; }
    public decimal Price { get; set; }
    public long ExpenseTypeId { get; set; }
    public string Date { get; set; }
    public long PayTypeId { get; set; }
    public string TrackingCode { get; set; }
    public long? PayToId { get; set; }
    public string Desc { get; set; }
    /// <summary>Optional: the project this expense belongs to.</summary>
    public long? ProjectId { get; set; }
}
