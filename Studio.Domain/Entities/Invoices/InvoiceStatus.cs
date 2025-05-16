namespace Studio.Domain.Entities.Invoices;

public class InvoiceStatus : BaseEntity<int>
{
    public string Title { get; set; }
    public bool Active { get; set; }
    public int Priority { get; set; }
    public string NotificationTemplate { get; set; }
    public bool IsRemovable { get; set; }
    public bool IsEditable { get; set; }
    public bool SendToFather { get; set; }
    public bool SendToMother { get; set; }
}
