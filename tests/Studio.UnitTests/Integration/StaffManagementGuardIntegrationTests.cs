using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// SEC-A03: the guard's queries (active roles, active-admin count, user-role lookup) against a real SQL Server.
/// Opt-in (<c>STUDIO_INTEGRATION_DB</c>). <b>Read-only</b> — the guard never writes. Needs a tenant with one active
/// Admin, one Secretary and one junior staff member (user-roles are discovered, not hard-coded).
/// </summary>
public class StaffManagementGuardIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }

    private sealed class Actor(long userId, long userRoleId, Roles role) : ICurrentUserService
    {
        public long UserId => userId;
        public long UserRoleId => userRoleId;
        public Roles Role => role;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("test");
    }

    private sealed record Staff(long UserRoleId, long UserId);

    private static async Task<(int TenantId, Staff Admin, Staff Secretary, Staff Junior, int ActiveAdmins)?> FindTenantAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            ;WITH r AS (
                SELECT ur.TenantId, ur.Id, ur.UserId, ur.RoleId
                FROM base.UserRole ur JOIN base.Person p ON p.Id = ur.UserId
                WHERE ur.Deleted = 0 AND ur.Active = 1 AND p.Active = 1 AND p.Deleted = 0)
            SELECT TOP 1 a.TenantId, a.Id, a.UserId, s.Id, s.UserId, j.Id, j.UserId,
                   (SELECT COUNT(DISTINCT UserId) FROM r WHERE r.TenantId = a.TenantId AND r.RoleId = 1)
            FROM r a
            JOIN r s ON s.TenantId = a.TenantId AND s.RoleId = 5
            JOIN r j ON j.TenantId = a.TenantId AND j.RoleId NOT IN (1, 5)
                    AND NOT EXISTS (SELECT 1 FROM r x WHERE x.UserId = j.UserId AND x.RoleId IN (1, 5))
            WHERE a.RoleId = 1
            ORDER BY a.TenantId, a.Id, s.Id, j.Id
            """;
        await using var reader = await command.ExecuteReaderAsync();
        if (!await reader.ReadAsync())
            return null;
        return (reader.GetInt32(0), new Staff(reader.GetInt64(1), reader.GetInt64(2)),
            new Staff(reader.GetInt64(3), reader.GetInt64(4)), new Staff(reader.GetInt64(5), reader.GetInt64(6)), reader.GetInt32(7));
    }

    private static StaffManagementGuard Guard(int tenantId, ICurrentUserService actor, out StudioDbContext db)
    {
        var tenant = new Tenant(tenantId);
        db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, tenant);
        return new StaffManagementGuard(new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance), actor);
    }

    [Fact]
    public async Task Hierarchy_is_enforced_against_real_data()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var found = await FindTenantAsync();
        Assert.True(found.HasValue, "integration DB needs a tenant with an active Admin, Secretary and junior staff member");
        var (tenantId, admin, secretary, junior, activeAdmins) = found.Value;

        var asSecretary = Guard(tenantId, new Actor(secretary.UserId, secretary.UserRoleId, Roles.Secretary), out var db1);
        await using (db1)
        {
            Assert.Equal(ErrorType.Forbidden, (await asSecretary.CanAssignRolesAsync(admin.UserId, [Roles.Designer], default)).ErrorType);
            Assert.Equal(ErrorType.Forbidden, (await asSecretary.CanAssignRolesAsync(junior.UserId, [Roles.Admin], default)).ErrorType);
            Assert.Equal(ErrorType.Forbidden, (await asSecretary.CanAssignRolesAsync(secretary.UserId, [Roles.Secretary], default)).ErrorType);
            // Any role change needs the staff-management page.
            var hasPage = await db1.Set<Permission>().AnyAsync(x => x.UserRoleId == secretary.UserRoleId && x.PageId == (short)Pages.Personnel);
            Assert.Equal(hasPage, (await asSecretary.CanAssignRolesAsync(junior.UserId, [Roles.Designer, Roles.Editor], default)).Success);

            Assert.Equal(ErrorType.Forbidden, (await asSecretary.CanManageUserAsync(admin.UserId, allowSelf: true, default)).ErrorType);
            Assert.True((await asSecretary.CanManageUserAsync(secretary.UserId, allowSelf: true, default)).Success); // own profile
            Assert.Equal(ErrorType.Forbidden, (await asSecretary.CanRemoveUserAsync(secretary.UserId, default)).ErrorType);
            Assert.Equal(ErrorType.Forbidden, (await asSecretary.CanSetPagesAsync(admin.UserRoleId, [], default)).ErrorType);
            Assert.Equal(ErrorType.Forbidden, (await asSecretary.CanSetPagesAsync(secretary.UserRoleId, [], default)).ErrorType);
            Assert.Equal(ErrorType.NotFound, (await asSecretary.CanSetPagesAsync(long.MaxValue, [], default)).ErrorType);
            Assert.True((await asSecretary.CanSetPagesAsync(junior.UserRoleId, [], default)).Success);
        }

        var asAdmin = Guard(tenantId, new Actor(admin.UserId, admin.UserRoleId, Roles.Admin), out var db2);
        await using (db2)
        {
            Assert.True((await asAdmin.CanAssignRolesAsync(secretary.UserId, [Roles.Secretary, Roles.Admin], default)).Success);
            Assert.True((await asAdmin.CanSetPagesAsync(junior.UserRoleId, [1, 2, 3], default)).Success);
            Assert.Equal(ErrorType.Forbidden, (await asAdmin.CanRemoveUserAsync(admin.UserId, default)).ErrorType); // self
        }

        // Another admin (not in the DB) trying to remove / demote this tenant's admin.
        var asOtherAdmin = Guard(tenantId, new Actor(long.MaxValue, long.MaxValue, Roles.Admin), out var db3);
        await using (db3)
        {
            var remove = await asOtherAdmin.CanRemoveUserAsync(admin.UserId, default);
            var demote = await asOtherAdmin.CanAssignRolesAsync(admin.UserId, [Roles.Secretary], default);
            if (activeAdmins == 1)
            {
                Assert.Equal(ErrorType.Conflict, remove.ErrorType);
                Assert.Equal(ErrorType.Conflict, demote.ErrorType);
            }
            else
            {
                Assert.True(remove.Success && demote.Success);
            }
        }
    }
}
