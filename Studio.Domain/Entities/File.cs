namespace Studio.Domain.Entities;

public class File : BaseEntity<Guid>
{
    public string Title { get; set; }
    public string Extention { get; set; }
    public string Path { get; set; }
    public long Size { get; set; }
}
