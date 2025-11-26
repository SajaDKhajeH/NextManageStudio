using FluentFTP;
using FluentFTP.Helpers;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Repositories;
using Studio.Shared.Constants;
using System.Net;

namespace Studio.Infrastructure.Services.FileUpload;

public class FtpUploader(ISettingRepo settingRepo, ICurrentTenantService currentTenantService) : IFileUploader
{
    public async Task<bool> UploadAsync(
        Stream content,
        string remoteFileName,
        CancellationToken ct)
    {
        var tenantId = currentTenantService.CurrentTenant.TenantId;
        string[] keys =
        {
                SettingKeys.FTPHost,
                SettingKeys.FTPUsername,
                SettingKeys.FTPPassword
            };
        var settings = await settingRepo.GetSettingsAsync(tenantId, keys, ct);

        if (settings.Count != keys.Length || settings.Any(x => string.IsNullOrEmpty(x.Value)))
        {
            return false;
        }

        string host = settings[SettingKeys.FTPHost];
        string userName = settings[SettingKeys.FTPUsername];
        string password = settings[SettingKeys.FTPPassword];
        using var client = new FtpClient(host, new NetworkCredential(userName, password));

        client.Connect();

        var remotePath = $"/files/{remoteFileName}";
        var status = client.UploadStream(content, remotePath, FtpRemoteExists.Overwrite, createRemoteDir: true, progress: null);

        client.Disconnect();

        return status.IsSuccess();
    }
}