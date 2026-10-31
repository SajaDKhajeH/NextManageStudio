namespace Studio.Domain.Dtos.Project;

public record CreateProjectVideoDto
(
    long    Id,
    int     TenantId,
    long    ProjectTimeId,
    string  Title,
    int     VideoDuration,
    int     VideoLength,
    long?   EditorId,
    long?    ClipTypeId,
    string  Description,
    string  DeliveryDate
);