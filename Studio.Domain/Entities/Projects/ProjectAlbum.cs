using Studio.Domain.Dtos.Project;

namespace Studio.Domain.Entities.Projects;

public class ProjectAlbum : BaseEntity, IProjectWork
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

    /// <summary>
    /// تاریخ شمسی تحویل آلبوم، مثل 1405/04/15
    /// </summary>
    public string DeliveryDate { get; set; }
    /// <inheritdoc/>
    public DateTime? DoneAtUtc { get; set; }
    /// <inheritdoc/>
    public long? DoneById { get; set; }





    public static ProjectAlbum Create(CreateProjectAlbumDto photo)
    {
        return new ProjectAlbum
        {
            Id = photo.Id,
            TenantId = photo.TenantId,
            ProjectTimeId = photo.ProjectTimeId,
            DesignerId = photo.DesignerId,
            SizeId = photo.SizeId,
            TypeId = photo.TypeId,
            PageCount = photo.PageCount,
            ExtraPageCount = photo.ExtraPageCount,
            Description = photo.Description,
            DeliveryDate = photo.DeliveryDate
        };
    }




    public override bool Equals(object obj)
    {
        if (obj is not ProjectAlbum other) return false;
        return Id == other.Id &&
               DesignerId == other.DesignerId &&
               SizeId == other.SizeId &&
               TypeId == other.TypeId &&
               PageCount == other.PageCount &&
               ExtraPageCount == other.ExtraPageCount &&
               Description == other.Description &&
               DeliveryDate == other.DeliveryDate;
    }
    public override int GetHashCode() => HashCode.Combine(Id, DesignerId, SizeId, TypeId, PageCount);

}