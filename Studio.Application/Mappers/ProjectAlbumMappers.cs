using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Mappers;

internal static class ProjectAlbumMappers
{
    public static ProjectAlbumItemModel ToDto(this ProjectAlbum album)
    {
        return new ProjectAlbumItemModel
        {
            Id = album.Id,
            Designer = album.Designer.ToCombo(),
            DesignerDescription = album.Description,
            DeliveryDate = album.DeliveryDate,
            ExtraSheetCount = album.ExtraPageCount,
            SheetCount = album.PageCount,
            Size = album.Size.ToCombo(),
            Type = album.Type.ToCombo()
        };
    }
}
