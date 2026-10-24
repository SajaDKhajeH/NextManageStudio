using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Mappers;

internal static class ProjectPhotoMappers
{
    public static ProjectPhotoItemModel ToDto(this ProjectPhoto photo)
    {
        return new ProjectPhotoItemModel
        {
            Id = photo.Id,
            Codes = photo.Codes,
            Designer = photo.Designer.ToCombo(),
            DesignerDescription = photo.DesignerDescription,
            DeliveryDate = photo.DeliveryDate,
            Duration = photo.Duration,
            SelectCount = photo.SelectCount,
            SheetUrl = photo.SheetUrl,
            ShotCount = photo.ShotCount,
            ThemeCount = photo.ThemeCount,
        };
    }
}