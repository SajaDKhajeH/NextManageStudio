using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Entities.Projects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Export;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>INFRA-02, opt-in, read-only: the export works for a tenant whose projects have times (it always threw).</summary>
public class TenantExportIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Export_succeeds_when_projects_have_times()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        const int tenantId = 2;

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, new Tenant(tenantId));
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        Assert.True(await db.Set<ProjectTime>().AnyAsync(), "integration DB needs a project with a time");

        var bytes = await new ExcelExportService(uow).ExportTenantDataAsync(tenantId, default);

        Assert.True(bytes.Length > 0);
    }

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }
}
