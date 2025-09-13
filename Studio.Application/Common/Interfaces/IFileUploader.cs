namespace Studio.Application.Common.Interfaces;

public interface IFileUploader
{
    Task<bool> UploadAsync(Stream content, string remoteFileName, CancellationToken ct);
}