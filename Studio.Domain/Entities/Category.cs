namespace Studio.Domain.Entities;

public class Category
{
    public short Id { get; set; }
    public string Title { get; set; }
    public bool IsSystemic { get; set; }
    public ICollection<Item> Items { get; set; }
}
