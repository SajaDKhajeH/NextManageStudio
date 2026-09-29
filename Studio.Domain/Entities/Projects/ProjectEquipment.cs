using Studio.Domain.Dtos.Project;

namespace Studio.Domain.Entities.Projects;

public class ProjectEquipment : BaseEntity
{
    public long ProjectTimeId { get; set; }
    public ProjectTime ProjectTime { get; set; }
    public long EquipmentId { get; set; }
    public Item Equipment { get; set; }
    public IranianMoney Cost { get; set; } = new IranianMoney(0);
    public string Description { get; set; }
    public static ProjectEquipment Create(CreateProjectEquipmentDto dto)
    {
        return new ProjectEquipment
        {
            Id = dto.Id,
            TenantId = dto.TenantId,
            ProjectTimeId = dto.ProjectTimeId,
            EquipmentId = dto.EquipmentId,
            Cost = dto.Cost,
            Description = dto.Description
        };
    }




    public override bool Equals(object obj)
    {
        if (obj is not ProjectEquipment other) return false;
        return Id == other.Id &&
               EquipmentId == other.EquipmentId &&
               Cost == other.Cost &&
               Description == other.Description;
    }
    public override int GetHashCode() => HashCode.Combine(Id, EquipmentId, Cost);

}