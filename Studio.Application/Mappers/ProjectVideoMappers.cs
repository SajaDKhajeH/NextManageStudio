using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Domain.Entities.Projects;

namespace Studio.Application.Mappers;

internal static class ProjectVideoMappers
{
    public static ProjectVideoItemModel ToDto(this ProjectVideo video)
    {
        return new ProjectVideoItemModel
        {
            Id = video.Id,
            ClipType = video.ClipItem.ToCombo(),
            Title = video.Title,
            Description = video.Description,
            DeliveryDate = video.DeliveryDate,
            Editor = video.Editor.ToCombo(),
            VideoDuration = video.VideoDuration,
            VideoLength = video.VideoLength
        };
    }
}
