namespace Studio.Application.Features.Costs.Commands.CreateCost;
public class CreateCostCommand : IRequest<Result<Guid>>
{
    public Guid CostTypeId { get; set; }
    public decimal Price { get; set; }
    public string Date { get; set; }
    public Guid PaidType { get; set; }
    public string RefNumber { get; set; }
    public Guid PaidFrom { get; set; }
    public Guid PaidTo { get; set; }
    public string Desc { get; set; }
}
