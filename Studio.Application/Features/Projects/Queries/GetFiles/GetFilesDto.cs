namespace Studio.Application.Features.Projects.Queries.GetFiles;

public class GetFilesDto
{
    public long Id { get; set; }
    public string Title { get; set; }
    public string Desc { get; set; }
    public string Url { get; set; }
    public string FileTitle { get; set; }
    public string DesignerFile { get; set; }
    public string DesignerFileTitle { get; set; }
}