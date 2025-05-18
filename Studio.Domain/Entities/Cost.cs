namespace Studio.Domain.Entities;

public class Cost : BaseEntity<Guid>
{
    public Guid ExpenseTypeId { get; set; }
    public Item ExpenseType { get; set; }
    public decimal Price { get; set; }
    public string Date { get; set; }
    public Guid PayTypeId { get; set; }
    public Item PayType { get; set; }
    public string TrackingCode { get; set; }
    public Guid PayFromId { get; set; }
    public User PayFrom { get; set; }
    public Guid? PayToId { get; set; }
    public User PayTo { get; set; }
    public User CreatedBy { get; set; }
    public string Description { get; set; }
}
