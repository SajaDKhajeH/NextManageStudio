namespace Studio.Application.Features.BasicInfo.Queries.GetAllSubItems;

public class GetAllSubItemsDto
{
    public Guid Id { get; set; }
    public string Title { get; set; }
    public bool Active { get; set; }
    public int Priority { get; set; }
}
