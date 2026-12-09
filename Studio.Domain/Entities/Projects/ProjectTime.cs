namespace Studio.Domain.Entities.Projects;

public class ProjectTime : BaseEntity
{
    public long ProjectId { get; set; }
    public Project Project { get; set; }
    public long? ScheduleId { get; set; }
    public Schedule Schedule { get; set; }

    /// <summary>
    /// تاریخ شمسی تایم پروژه، مثل 1405/04/15
    /// </summary>
    public string Date { get; set; }

    /// <summary>
    /// ساعت تایم پروژه
    /// </summary>
    public TimeSpan? Time { get; set; }

    public long LocationId { get; set; }
    public Item Location { get; set; }
    public long HallId { get; set; }
    public Item Hall { get; set; }

    /// <summary>
    /// مدت زمان تایم پروژه (دقیقه)
    /// </summary>
    public int? Duration { get; set; }

    /// <summary>
    /// Staff team
    /// </summary>
    public bool StaffsActive { get; set; }
    /// <summary>
    /// Staff team
    /// </summary>
    public ICollection<ProjectStaff> Staffs { get; set; }
    public bool PhotosActive { get; set; }
    public ICollection<ProjectPhoto> Photos { get; set; }
    public bool VideosActive { get; set; }
    public ICollection<ProjectVideo> Videos { get; set; }
    public bool AlbumActive { get; set; }
    public ICollection<ProjectAlbum> Albums { get; set; }
    public bool EquipmentsActive { get; set; }
    public ICollection<ProjectEquipment> Equipments { get; set; }







    public override bool Equals(object obj)
    {
        if (obj is not ProjectTime other) return false;
        return Date == other.Date &&
               Time == other.Time &&
               LocationId == other.LocationId &&
               HallId == other.HallId &&
               Duration == other.Duration &&
               StaffsActive == other.StaffsActive &&
               PhotosActive == other.PhotosActive &&
               VideosActive == other.VideosActive &&
               AlbumActive == other.AlbumActive &&
               EquipmentsActive == other.EquipmentsActive &&
               (Staffs ?? []).OrderBy(x => x.Id).SequenceEqual((other.Staffs ?? []).OrderBy(x => x.Id)) &&
               (Photos ?? []).OrderBy(x => x.Id).SequenceEqual((other.Photos ?? []).OrderBy(x => x.Id)) &&
               (Videos ?? []).OrderBy(x => x.Id).SequenceEqual((other.Videos ?? []).OrderBy(x => x.Id)) &&
               (Equipments ?? []).OrderBy(x => x.Id).SequenceEqual((other.Equipments ?? []).OrderBy(x => x.Id)) &&
               (Albums ?? []).OrderBy(x => x.Id).SequenceEqual((other.Albums ?? []).OrderBy(x => x.Id));
    }

    public override int GetHashCode() =>
        HashCode.Combine(Date, Time, LocationId, HallId, StaffsActive, PhotosActive, VideosActive, AlbumActive);
}
