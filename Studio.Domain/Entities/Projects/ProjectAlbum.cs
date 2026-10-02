using Studio.Domain.Dtos.Project;

namespace Studio.Domain.Entities.Projects;

public class ProjectAlbum : BaseEntity
{
    public long ProjectTimeId { get; set; }
    public ProjectTime ProjectTime { get; set; }
    public long? DesignerId { get; set; }
    public User Designer { get; set; }
    public long? SizeId { get; set; }
    public Item Size { get; set; }
    public long? TypeId { get; set; }
    public Item Type { get; set; }
    public int? PageCount { get; set; }
    public int? ExtraPageCount { get; set; }
    public string Description { get; set; }





    public static ProjectAlbum Create(CreateProjectAlbumDto photo)
    {
        return new ProjectAlbum
        {
            DesignerId = photo.DesignerId,
            SizeId = photo.SizeId,
            TypeId = photo.TypeId,
            PageCount = photo.PageCount,
            ExtraPageCount = photo.ExtraPageCount,
            Description = photo.Description
        };
    }




    public override bool Equals(object obj)
    {
        if (obj is not ProjectAlbum other) return false;
        return DesignerId == other.DesignerId &&
               SizeId == other.SizeId &&
               TypeId == other.TypeId &&
               PageCount == other.PageCount &&
               ExtraPageCount == other.ExtraPageCount &&
               Description == other.Description;
    }
    public override int GetHashCode() => HashCode.Combine(DesignerId, SizeId, TypeId, PageCount);

}