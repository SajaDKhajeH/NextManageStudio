using Studio.Application.Features.Projects.Queries.GetFiles;

namespace Studio.Application.Features.Projects.Queries.GetCustomerProjects;

public class GetCustomerProjectDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string StatusTitle { get; set; }
    public string StatusColor { get; set; }
    public string DeliverDate { get; set; }
    public List<GetCustomerFileDto> Pictures { get; set; }
}
public class GetCustomerFileDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Url { get; set; }
    public bool HasFeedback { get; set; }
    public bool IsApproved { get; set; }
    public string RejectionReason{ get; set; }
}
