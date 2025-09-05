namespace Studio.Domain.Entities;

public class Cost : BaseEntity<long>
{
    public long ExpenseTypeId { get; set; }
    public Item ExpenseType { get; set; }
    public decimal Price { get; set; }
    public string Date { get; set; }
    public long PayTypeId { get; set; }
    public Item PayType { get; set; }
    public string TrackingCode { get; set; }
    public long PayFromId { get; set; }
    public User PayFrom { get; set; }
    public long? PayToId { get; set; }
    public User PayTo { get; set; }
    public User CreatedBy { get; set; }
    public string Description { get; set; }
}
