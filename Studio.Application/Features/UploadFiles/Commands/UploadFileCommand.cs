namespace Studio.Application.Features.UploadFiles.Commands;

public record UploadFileCommand(
    string FileName,
    Stream Content
    ) : IRequest<Result>;
