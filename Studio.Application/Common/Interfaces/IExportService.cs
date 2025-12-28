namespace Studio.Application.Common.Interfaces;

public interface IExportService
{
    Task<byte[]> ExportTenantDataAsync(int tenantId, CancellationToken ct);
}