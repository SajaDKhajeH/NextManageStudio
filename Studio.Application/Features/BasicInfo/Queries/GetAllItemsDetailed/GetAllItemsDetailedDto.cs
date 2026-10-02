namespace Studio.Application.Features.BasicInfo.Queries.GetAllItemsDetailed;

public class GetAllItemsDetailedDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Color { get; set; }
    public int Priority { get; set; }
    public long? ParentId { get; set; }
    public string ParentTitle { get; set; }
    public long? DefaultProjectTypeId { get; set; }
    public string DefaultProjectTypeTitle { get; set; }
}
