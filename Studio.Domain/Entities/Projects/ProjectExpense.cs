namespace Studio.Domain.Entities.Projects;

public class ProjectExpense
{
    public Guid Id { get; set; }
    public Guid ItemId { get; set; }
    public string Title { get; set; }
    public decimal Price { get; set; }
    public string Description { get; set; }
}
