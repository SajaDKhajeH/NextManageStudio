namespace Studio.Domain.Entities;

public class ProductGroup : BaseEntity<int>
{
    public ProductGroup()
    {
            
    }
    public ProductGroup(string title)
    {
        Title = title;
    }
    public string Title { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public string Description { get; set; } = string.Empty;
}
