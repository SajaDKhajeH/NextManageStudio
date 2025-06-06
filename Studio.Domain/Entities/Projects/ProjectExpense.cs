namespace Studio.Domain.Entities.Projects;

public class ProjectExpense
{
    public Guid Id { get; set; }
    public decimal Price { get; set; }
    public string Description { get; set; }
}
