using Studio.Domain.Dtos.Project;

namespace Studio.Domain.Entities.Projects;

public class ProjectStaff : BaseEntity
{
    public long ProjectTimeId { get; set; }
    public ProjectTime ProjectTime { get; set; }
    public long StaffUserRoleId { get; set; }
    public UserRole StaffUserRole { get; set; }
    /// <summary>The amount typed for this person on this time. Zero = nothing was typed, so the pay rules decide.</summary>
    public IranianMoney Fee { get; set; } = new IranianMoney(0);
    /// <summary>«بدون دستمزد»: somebody decided this work is not paid. Never the same as an empty fee.</summary>
    public bool NoPay { get; set; }
    public static ProjectStaff Create(CreateProjectStaffDto dto)
    {
        return new ProjectStaff
        {
            Id = dto.Id,
            TenantId = dto.TenantId,
            ProjectTimeId = dto.ProjectTimeId,
            StaffUserRoleId = dto.StaffUserRoleId,
            Fee = dto.Fee,
            NoPay = dto.NoPay
        };
    }


    public override bool Equals(object obj)
    {
        if (obj is not ProjectStaff other) return false;
        return Id == other.Id &&
               StaffUserRoleId == other.StaffUserRoleId &&
               NoPay == other.NoPay &&
               Fee == other.Fee;
    }
    public override int GetHashCode() => HashCode.Combine(Id, StaffUserRoleId, Fee);
}
