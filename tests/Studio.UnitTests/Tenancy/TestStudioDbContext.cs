using Microsoft.EntityFrameworkCore;
using Studio.Application.Common.Interfaces;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Tenancy;

/// <summary>Builds a real <see cref="StudioDbContext"/> (SQL Server provider, never connected) for model/change-tracker tests.</summary>
internal static class TestStudioDbContext
{
    private sealed class NoUser : ICurrentUserService
    {
        public long UserId => 0;
        public long UserRoleId => 0;
        public Roles Role => default;
        public bool IsStaffTeam => false;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class FixedTenant(int? tenantId) : ICurrentTenantService
    {
        public TenantContext CurrentTenant => tenantId is null ? null! : new TenantContext { TenantId = tenantId.Value };
    }

    public static ICurrentUserService NoUserService { get; } = new NoUser();
    public static ICurrentTenantService NoTenantService { get; } = new FixedTenant(null);

    /// <param name="requestTenant">Tenant of the simulated HTTP request; <c>null</c> = no request tenant (system scope).</param>
    public static StudioDbContext Create(int? requestTenant)
    {
        var options = new DbContextOptionsBuilder<StudioDbContext>()
            .UseSqlServer("Server=unused;Database=unused;TrustServerCertificate=true")
            .Options;
        var context = new StudioDbContext(options, new NoUser(), new FixedTenant(requestTenant));
        _ = context.Model; // force OnConfiguring so CurrentTenantId reflects the request tenant
        return context;
    }
}
