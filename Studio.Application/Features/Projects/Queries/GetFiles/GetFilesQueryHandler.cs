using Studio.Application.Common.Interfaces;
using Studio.Domain.Repositories;

namespace Studio.Application.Features.Projects.Queries.GetFiles;

public class GetFilesQueryHandler(
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo,
    ICurrentUserService currentUserService
    ) : IRequestHandler<GetFilesQuery, Result<List<GetFilesDto>>>
{
    public async Task<Result<List<GetFilesDto>>> Handle(GetFilesQuery request, CancellationToken ct)
    {
        string baseUrl = await settingRepo.GetBaseUrlAsync(ct);
        List<GetFilesDto> files = new List<GetFilesDto>();

        //TODO:
        var isStaffTeam = currentUserService.IsStaffTeam;
        if (request.ProjectFileType == Domain.Enums.ProjectFileTypes.Picture)
        {

            files = await uow.ProjectPhotos.Where(x => x.ProjectTime.ProjectId == request.ProjectId)
                .Where(x => x.ProjectTime.PhotosActive)
                .Where(x => isStaffTeam || x.DesignerId == null || (x.DesignerId ?? 0) == currentUserService.UserId)
                            .Select(x => new GetFilesDto
                            {
                                Id = x.Id,
                                Title = x.Codes == null ? "" : string.Join(",", x.Codes),
                                Desc = x.DesignerDescription,
                                Url = x.SheetUrl,//(x.File != null && x.File.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.File.Path}" : "",
                                //FileTitle = (x.File != null && x.File.IsUploaded) ? x.File.Title : "",
                                //DesignerFile = (x.WorkerFile != null && x.WorkerFile.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.WorkerFile.Path}" : "",
                                //DesignerFileTitle = (x.WorkerFile != null && x.WorkerFile.IsUploaded) ? x.WorkerFile.Title : "",
                            }).ToListAsync(ct);
        }
        else if (request.ProjectFileType == Domain.Enums.ProjectFileTypes.Album)
        {
            files = await uow.ProjectAlbums
                .AsNoTracking()
                .Where(x => x.ProjectTime.ProjectId == request.ProjectId)
                .Where(x => x.ProjectTime.AlbumActive)
                .Where(x => isStaffTeam || x.DesignerId == null || (x.DesignerId ?? 0) == currentUserService.UserId)
                .OrderBy(x => x.Id)
                            .Select(x => new GetFilesDto
                            {
                                Id = x.Id,
                                Title = x.Type == null ? "-" : x.Type.Title,
                                Desc = x.Size == null ? "-" : x.Size.Title ?? "-",
                                SizeTitle = x.Size == null ? null : x.Size.Title,
                                TypeTitle = x.Type == null ? null : x.Type.Title,
                                PageCount = x.PageCount,
                                ExtraPageCount = x.ExtraPageCount,
                                DeliveryDate = x.DeliveryDate,
                                DesignerDescription = x.Description,
                                DesignerName = x.Designer == null ? null : x.Designer.FirstName + " " + x.Designer.LastName,
                            }).ToListAsync(ct);

            // An album-less project is a normal state, not an error (the album card shows its own "no album" text).
            return Result<List<GetFilesDto>>.Ok(files);
        }
        if (request.ProjectFileType == Domain.Enums.ProjectFileTypes.Video)
        {
            files = await uow.ProjectVideos.Where(x => x.ProjectTime.ProjectId == request.ProjectId)
                .Where(x => x.ProjectTime.VideosActive)
                .Where(x => isStaffTeam || x.EditorId == null || (x.EditorId ?? 0) == currentUserService.UserId)
                            .Select(x => new GetFilesDto
                            {
                                Id = x.Id,
                                Title = x.Title,
                                Desc = x.Description,
                                //Url = x.,//(x.File != null && x.File.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.File.Path}" : "",
                                //FileTitle = (x.File != null && x.File.IsUploaded) ? x.File.Title : "",
                                //DesignerFile = (x.WorkerFile != null && x.WorkerFile.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.WorkerFile.Path}" : "",
                                //DesignerFileTitle = (x.WorkerFile != null && x.WorkerFile.IsUploaded) ? x.WorkerFile.Title : "",
                            }).ToListAsync(ct);
        }

        if (files.Any())
            return Result<List<GetFilesDto>>.Ok(files);
        else
            return Result<List<GetFilesDto>>.Failed("فایلی برای نمایش وجود ندارد!");
    }
}