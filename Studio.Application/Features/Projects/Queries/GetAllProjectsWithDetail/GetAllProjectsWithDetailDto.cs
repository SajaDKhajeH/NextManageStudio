namespace Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;

public class GetAllProjectsWithDetailDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public string Family { get; set; }
    public bool Urgent { get; set; }
    public decimal DebtAmount { get; set; }
    public bool Debt { get; set; }
    public string Date { get; set; }
}
