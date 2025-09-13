using Studio.Application.Common.Interfaces;

namespace Studio.Application.Features.UploadFiles.Commands;

public class UploadFileCommandHandler(IFileUploader fileUploader) : IRequestHandler<UploadFileCommand, Result>
{
    public async Task<Result> Handle(UploadFileCommand request, CancellationToken ct)
    {
        if (request.Content == null || request.Content.Length == 0)
            return Result.Failed("فایلی برای آپلود ارسال نشده.");

        //var tempPath = Path.GetTempFileName();

        //using (var stream = File.Create(tempPath))
        //{
        //    await request.Content.CopyToAsync(stream, cancellationToken);
        //}

        var result = await fileUploader.UploadAsync(request.Content, request.FileName, ct);
        if (!result)
            return Result.Failed("خطا در آپلود");

        return Result.Ok();
    }
}