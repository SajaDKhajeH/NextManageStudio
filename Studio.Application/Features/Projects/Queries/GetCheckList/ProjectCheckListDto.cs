using System.Text.Json.Serialization;

namespace Studio.Application.Features.Projects.Queries.GetCheckList;

public class ProjectCheckListDto
{
    [JsonIgnore]
    public Guid Id { get; set; }
    public string Title { get; set; }
    public bool? Done { get; set; }
    public string Creator { get; set; }
    public string DateTime { get; set; }
}
