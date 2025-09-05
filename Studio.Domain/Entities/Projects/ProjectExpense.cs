namespace Studio.Domain.Entities.Projects;

public class ProjectExpense
{
    public long Id { get; set; }
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public ProjectExpenseTypes ProjectExpenseType { get; set; }
    public long ItemId { get; set; }
    public string Title { get; set; }
    public decimal Price { get; set; }
    public string Description { get; set; }
}
