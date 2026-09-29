using Studio.Domain.Dtos.Project;

namespace Studio.Domain.Entities.Projects;

public class ProjectStaff : BaseEntity
{
    public long ProjectTimeId { get; set; }
    public ProjectTime ProjectTime { get; set; }
    public long StaffUserRoleId { get; set; }
    public UserRole StaffUserRole { get; set; }
    public IranianMoney Fee { get; set; } = new IranianMoney(0);
    public static ProjectStaff Create(CreateProjectStaffDto dto)
    {
        return new ProjectStaff
        {
            Id = dto.Id,
            TenantId = dto.TenantId,
            ProjectTimeId = dto.ProjectTimeId,
            StaffUserRoleId = dto.StaffUserRoleId,
            Fee = dto.Fee
        };
    }


    public override bool Equals(object obj)
    {
        if (obj is not ProjectStaff other) return false;
        return Id == other.Id &&
               StaffUserRoleId == other.StaffUserRoleId &&
               Fee == other.Fee;
    }
    public override int GetHashCode() => HashCode.Combine(Id, StaffUserRoleId, Fee);
}
