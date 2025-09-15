using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.UploadFiles.Commands;

public class UploadFileCommandHandler(IStudioUnitOfWork uow, IFileUploader fileUploader) : IRequestHandler<UploadFileCommand, Result<long>>
{
    public async Task<Result<long>> Handle(UploadFileCommand request, CancellationToken ct)
    {
        if (request.Content == null || request.Content.Length == 0)
            return Result<long>.Failed("فایلی برای آپلود ارسال نشده.");

        //var file = new Domain.Entities.File(
        //    request.FileName,
        //    Path.GetExtension(request.FileName),
        //    request.Path,
        //    request.Content.Length
        //    );

        //uow.Files.Add(file);
        //var result = await uow.SaveChangesAsync(ct);
        //if (!result.Success)
        //    return Result<long>.Failed("خطا در ذخیره اطلاعات فایل.");

        //var resultUpload = await fileUploader.UploadAsync(request.Content, request.FileName, ct);
        //if (!resultUpload)
        //    return Result<long>.Failed("خطا در آپلود");

        //file.SetUploaded();
        //result = await uow.SaveChangesAsync(ct);
        //if (!result.Success)
        //    return Result<long>.Failed("خطا در ذخیره اطلاعات آپلود فایل.");

        return Result<long>.Ok(0);
    }
}