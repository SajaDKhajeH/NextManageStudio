using System.ComponentModel;

namespace Studio.Application.Features.Costs.Commands.CreateCost;
public class CreateCostCommand : IRequest<Result<Guid>>
{
    public Guid PayFromId { get; set; }
    public decimal Price { get; set; }
    public Guid ExpenseTypeId { get; set; }
    public string Date { get; set; }
    public Guid PayTypeId { get; set; }
    public string TrackingCode { get; set; }
    public Guid? PayToId { get; set; }
    public string Desc { get; set; }
}
