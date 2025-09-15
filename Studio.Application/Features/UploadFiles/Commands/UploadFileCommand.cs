namespace Studio.Application.Features.UploadFiles.Commands;

public record UploadFileCommand(
    string FileName,
    string Path,
    Stream Content
    ) : IRequest<Result<long>>;
