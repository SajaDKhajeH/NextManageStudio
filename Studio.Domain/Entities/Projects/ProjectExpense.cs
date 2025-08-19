namespace Studio.Domain.Entities.Projects;

public class ProjectExpense
{
    public Guid Id { get; set; }
    public Guid ProjectId { get; set; }
    public Project Project { get; set; }
    public ProjectExpenseTypes ProjectExpenseType { get; set; }
    public Guid ItemId { get; set; }
    public string Title { get; set; }
    public decimal Price { get; set; }
    public string Description { get; set; }
}
