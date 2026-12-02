namespace Studio.Domain.Dtos.Project;

public record CreateProjectEquipmentDto
(
    long Id,
    int TenantId,
    long ProjectTimeId,
    long EquipmentId,
    IranianMoney Cost,
    string Description
);