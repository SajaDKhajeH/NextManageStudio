using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Alerts;
using Studio.Application.Features.CustomerProfile;
using Studio.Application.Features.Roles.Commands.AssignRole;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Users.StaffManagement;
using Studio.Domain.Entities;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>Runs every profile query against SQL Server (translation errors only show up there).</summary>
public class CustomerProfileIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Caller(Roles role) : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId { get; set; }
        public Roles Role => role;
        public bool IsStaffTeam => role is Roles.Admin or Roles.Secretary;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("test");
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public int Id { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = Id };
        public void SetTenant(TenantContext tenant) => Id = tenant.TenantId;
    }

    [Fact]
    public async Task Header_and_every_section_run_on_sql_server()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("profile test", "09120000000", $"prf-{Guid.NewGuid():N}"[..20] + ".test", "profile test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);

            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            var family = new Family { Title = "خانواده", Active = true, Address = "", CreatedById = admin.Id };
            db.Add(family);
            await db.SaveChangesAsync();

            var tenant = new Tenant { Id = tenantId };
            var user = new Caller(Roles.Admin) { UserId = admin.Id };
            var access = new CustomerProfileAccess(uow, user);
            var alerts = new AlertAccess(uow, user);

            var header = await new GetCustomerProfileQueryHandler(uow, tenant, access, alerts)
                .Handle(new GetCustomerProfileQuery(family.Id), default);
            Assert.True(header.Success, header.Message);

            var sections = new GetCustomerProfileSectionQueryHandler(uow, tenant, access, alerts, new CustomerProfileReader(db));
            foreach (var section in header.Data.AllowedSections)
            {
                var result = await sections.Handle(new() { FamilyId = family.Id, Section = section }, default);
                Assert.True(result.Success, $"{section}: {result.Message}");
            }

            // A new secretary gets the page by default and can therefore open the profile.
            var secretary = new User { FirstName = "منشی", LastName = "تازه", UserName = "sec", Password = "x", Mobile = "09120000002", CreatedById = admin.Id };
            db.Add(secretary);
            await db.SaveChangesAsync();
            var assigned = await new AssignRoleCommandHandler(uow, new StaffManagementGuard(uow, user))
                .Handle(new AssignRoleCommand(secretary.Id, [nameof(Roles.Secretary)]), default);
            Assert.True(assigned.Success, assigned.Message);
            var userRole = await db.Set<UserRole>().SingleAsync(x => x.UserId == secretary.Id);
            var secretaryAccess = new CustomerProfileAccess(uow, new Caller(Roles.Secretary) { UserId = secretary.Id, UserRoleId = userRole.Id });
            Assert.True(await secretaryAccess.CanViewAsync(default));
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }
}
