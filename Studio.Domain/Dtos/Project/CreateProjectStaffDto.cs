namespace Studio.Domain.Dtos.Project;

public record CreateProjectStaffDto
(
    long            Id,
    int             TenantId,
    long            ProjectTimeId,
    long            StaffUserRoleId,
    IranianMoney    Fee
);
