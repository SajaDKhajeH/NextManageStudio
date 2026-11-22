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

    // Album rows only (GET /Project/GetAlbums — DesignerProcessAlbum "اطلاعات آلبوم"); null for photos/videos.
    public string SizeTitle { get; set; }
    public string TypeTitle { get; set; }
    public int? PageCount { get; set; }
    public int? ExtraPageCount { get; set; }
    /// <summary>Shamsi delivery date, e.g. 1405/04/15.</summary>
    public string DeliveryDate { get; set; }
    public string DesignerDescription { get; set; }
    public string DesignerName { get; set; }
}