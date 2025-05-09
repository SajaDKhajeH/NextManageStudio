namespace Studio.Domain.Entities;

public class ProductGroup : BaseEntity<int>
{
    public string Title { get; set; } = string.Empty;
    public bool Active { get; set; } = true;
    public string Desc { get; set; } = string.Empty;
}
