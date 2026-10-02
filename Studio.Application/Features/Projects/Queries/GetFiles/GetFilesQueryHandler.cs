using Studio.Domain.Repositories;

namespace Studio.Application.Features.Projects.Queries.GetFiles;

public class GetFilesQueryHandler(
    IStudioUnitOfWork uow,
    ISettingRepo settingRepo
    ) : IRequestHandler<GetFilesQuery, Result<List<GetFilesDto>>>
{
    public async Task<Result<List<GetFilesDto>>> Handle(GetFilesQuery request, CancellationToken ct)
    {
        string baseUrl = await settingRepo.GetBaseUrlAsync(ct);
        //TODO:
        //var files = await uow.ProjectFiles
        //    .Where(x => x.ProjectId == request.ProjectId && x.ProjectFileType == request.ProjectFileType)
        //    .Select(x => new GetFilesDto
        //    {
        //        Id = x.Id,
        //        Title = x.Title,
        //        Desc = x.Description,
        //        Url = (x.File != null && x.File.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.File.Path}" : "",
        //        FileTitle = (x.File != null && x.File.IsUploaded) ? x.File.Title : "",
        //        DesignerFile = (x.WorkerFile != null && x.WorkerFile.IsUploaded && !string.IsNullOrEmpty(baseUrl)) ? $"{baseUrl}{x.WorkerFile.Path}" : "",
        //        DesignerFileTitle = (x.WorkerFile != null && x.WorkerFile.IsUploaded) ? x.WorkerFile.Title : "",
        //    }).ToListAsync(ct);

        //return Result<List<GetFilesDto>>.Ok(files);


        return Result<List<GetFilesDto>>.Ok(null);

    }
}