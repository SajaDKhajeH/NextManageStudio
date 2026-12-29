using Studio.Domain.Dtos.Project;

namespace Studio.Domain.Entities.Projects;

public class ProjectPhoto : BaseEntity, IProjectWork
{
    public long ProjectTimeId { get; set; }
    public ProjectTime ProjectTime { get; set; }
    public long? DesignerId { get; set; }
    public User Designer { get; set; }
    public int? SelectCount { get; set; }
    public int? ThemeCount { get; set; }
    public int? ShotCount { get; set; }
    public string DesignerDescription { get; set; }
    public string SheetUrl { get; set; }
    public string[] Codes { get; set; }

    /// <summary>
    /// تاریخ شمسی تحویل عکس، مثل 1405/04/15
    /// </summary>
    public string DeliveryDate { get; set; }
    /// <inheritdoc/>
    public DateTime? DoneAtUtc { get; set; }
    /// <inheritdoc/>
    public long? DoneById { get; set; }
    public static ProjectPhoto Create(CreateProjectPhotoDto photo)
    {
        return new ProjectPhoto
        {
            Id = photo.Id,
            TenantId = photo.TenantId,
            ProjectTimeId = photo.ProjectTimeId,
            DesignerId = photo.DesignerId,
            SelectCount = photo.SelectCount,
            ThemeCount = photo.ThemeCount,
            ShotCount = photo.ShotCount,
            DesignerDescription = photo.DesignerDescription,
            SheetUrl = photo.SheetUrl,
            Codes = photo.Codes,
            DeliveryDate = photo.DeliveryDate,
        };
    }



    public override bool Equals(object obj)
    {
        if (obj is not ProjectPhoto other) return false;
        return Id == other.Id &&
               DesignerId == other.DesignerId &&
               SelectCount == other.SelectCount &&
               ThemeCount == other.ThemeCount &&
               ShotCount == other.ShotCount &&
               DesignerDescription == other.DesignerDescription &&
               SheetUrl == other.SheetUrl &&
               DeliveryDate == other.DeliveryDate &&
               (Codes ?? []).SequenceEqual(other.Codes ?? []);
    }
    public override int GetHashCode() => HashCode.Combine(Id, DesignerId, SelectCount);

}
