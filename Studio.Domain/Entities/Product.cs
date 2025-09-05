namespace Studio.Domain.Entities;

public class Product : BaseEntity<long>
{
    public string Title { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public decimal? SalePrice { get; set; }
    public decimal? BuyPriceInitialInventory { get; set; }
    public int? InitialInventoryCount { get; set; }
    public long GroupId { get; set; }
    public Item Group { get; set; }
    public string Description { get; set; } = string.Empty;
    public int Priority { get; set; }
    public bool CheckInventory { get; set; } = false;
}
