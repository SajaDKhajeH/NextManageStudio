namespace Studio.Domain.Entities;

public class File : BaseEntity
{
    //public File(string title, string extention, string path, long size)
    //{
    //    Title = title;
    //    Extention = extention;
    //    Path = path;
    //    Size = size;
    //}

    public string Title { get; set; }
    public string Extention { get; set; }
    public string Path { get; set; }
    public long Size { get; set; }
    public bool IsUploaded { get; set; }
    public DateTime? UploadTime { get; set; }

    //public void SetUploaded()
    //{
    //    IsUploaded = true;
    //    UploadTime = DateTime.UtcNow;
    //}
}
