namespace Studio.Domain.Dtos.Project;

public record CreateProjectPhotoDto
(
    long    Id,
    int     TenantId,
    long    ProjectTimeId,
    long?   DesignerId,
    int?    Duration,
    int?    SelectCount,
    int?    ThemeCount,
    int?    ShotCount,
    string  DesignerDescription,
    string  SheetUrl,
    string[] Codes,
    string  DeliveryDate
);