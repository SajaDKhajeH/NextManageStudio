using Studio.Application.Dtos;

namespace Studio.Application.Features.Projects.Commands.Shared;

public class ProjectFileItemModel
{
    public long? Id { get; set; }
    public string Code { get; set; }
    public string Desc { get; set; }
    public bool NeedUpload { get; set; }
    public long? FileId { get; set; }
    public string Url { get; set; }
    public string FileTitle { get; set; }
    public ItemComboBoxDto Worker { get; set; }
}
