namespace Studio.Domain.Entities.Permissions;

public class Page
{
    public short Id { get; set; }
    public string Title { get; set; }
    public string Name { get; set; }
    public int Priority { get; set; }
    public bool ShowOnMenu { get; set; }
    public string Icon { get; set; }    
    public ICollection<Permission> Permissions { get; set; }
}
