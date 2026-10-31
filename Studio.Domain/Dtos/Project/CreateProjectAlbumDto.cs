namespace Studio.Domain.Dtos.Project;

public record CreateProjectAlbumDto
(
    long? DesignerId,
    long? SizeId,
    long? TypeId,
    int? PageCount,
    int? ExtraPageCount,
    string Description,
    string DeliveryDate
);