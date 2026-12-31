using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Onboarding;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Application.Features.Tenants.Commands.UpdateTenant;
using Studio.Application.Features.Tenants.MoneyUnit;
using Studio.Application.Features.Tenants.Queries.GetTenant;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// APP-004 / SEC-A07: tenant creation against a real SQL Server. Opt-in (<c>STUDIO_INTEGRATION_DB</c>). The handler joins
/// the test's own transaction (<c>ExecuteInTransactionAsync</c> joins an ambient one), which is rolled back at the end —
/// nothing is left in the database.
/// </summary>
public class CreateTenantIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class SeededTenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = id };
    }

    [Fact]
    public async Task Creates_tenant_admin_and_seed_atomically_and_rejects_the_same_domain_in_another_spelling()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var hasher = new Pbkdf2PasswordHasher();
        var domain = $"app004-{Guid.NewGuid():N}"[..20] + ".test";

        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, hasher).Handle(
                new CreateTenantCommand("APP-004 test", "09120000000", domain, "APP-004 test", ""), default);

            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            Assert.Equal("admin", created.Data.AdminUserName);
            Assert.NotEqual("1", created.Data.AdminPassword);

            var admin = await db.Set<User>().IgnoreQueryFilters()
                .SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            Assert.NotEqual(PasswordVerificationOutcome.Failed, hasher.Verify(admin.Password, created.Data.AdminPassword));
            Assert.False(await db.Set<User>().IgnoreQueryFilters().AnyAsync(x => x.TenantId == tenantId && x.UserName == "m"));

            var projectTypes = await db.Set<Item>().IgnoreQueryFilters()
                .Where(x => x.TenantId == tenantId && x.CategoryId == (short)Studio.Domain.Enums.Categories.ProjectType)
                .ToListAsync();
            Assert.All(projectTypes, pt => Assert.NotNull(pt.NotificationTemplateId));

            // The getting-started page of the new studio: only the seeded project types are there.
            var onboarding = await new GetOnboardingStatusQueryHandler(uow, new SeededTenant(tenantId)).Handle(new(), default);
            Assert.True(onboarding.Data.AutoOpen);
            Assert.Equal([OnboardingSteps.ProjectTypes], onboarding.Data.Steps.Where(x => x.Done).Select(x => x.Key));

            // Same domain, other spelling → Conflict (canonical host comparison).
            var duplicate = await new CreateTenantCommandHandler(uow, hasher).Handle(
                new CreateTenantCommand("dup", "09120000000", "https://WWW." + domain + "/", "dup", ""), default);
            Assert.Equal(ErrorType.Conflict, duplicate.ErrorType);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }

    /// <summary>The unit is a setting of the edited studio, while the request belongs to the studio the admin signed in through.</summary>
    [Fact]
    public async Task The_money_unit_of_another_studio_is_read_and_changed_from_the_customer_management()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        StudioDbContext NewDb(ICurrentTenantService tenant) => new(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options, TestStudioDbContext.NoUserService, tenant);
        StudioUnitOfWork NewUow(ICurrentTenantService tenant) => new(NewDb(tenant), NullLogger<StudioUnitOfWork>.Instance);
        async Task<int> CreateAsync(string host, bool isToman)
        {
            await using var uow = NewUow(TestStudioDbContext.NoTenantService);
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher())
                .Handle(new CreateTenantCommand("unit test", "09120000000", host, "unit test", "", IsToman: isToman), default);
            Assert.True(created.Success, created.Message);
            return created.Data.TenantId;
        }
        async Task<bool> UnitOfAsync(int id, ICurrentTenantService admin)
        {
            await using var uow = NewUow(admin);
            return (await new GetTenantQueryHandler(uow).Handle(new GetTenantQuery(id), default)).Data.IsToman;
        }

        var host = $"{Guid.NewGuid():N}"[..12] + ".test";
        var own = await CreateAsync("own-" + host, true);
        var other = await CreateAsync(host, true);
        Assert.False(await UnitOfAsync(await CreateAsync("rial-" + host, false), new SeededTenant(own)));

        foreach (var isToman in new[] { false, true })
        {
            await using (var db = NewDb(new SeededTenant(own)))
            {
                var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
                var saved = await new UpdateTenantCommandHandler(uow, new SeededTenant(own), new NoDirectory(),
                    new MoneyUnitChanges(uow, new MoneyUnitStore(db), new NoAlertSignal()), NullLogger<UpdateTenantCommandHandler>.Instance).Handle(
                    new UpdateTenantCommand(other, "unit test", "09120000000", host, "unit test", "", null!, null!, null!, null!, null!, true, IsToman: isToman), default);
                Assert.True(saved.Success, saved.Message);
            }
            Assert.Equal(isToman, await UnitOfAsync(other, new SeededTenant(own)));
            Assert.True(await UnitOfAsync(own, new SeededTenant(own)));
        }
    }

    private sealed class NoDirectory : ITenantDirectory
    {
        public Task<TenantContext?> FindActiveByApiKeyAsync(string apiKey, CancellationToken ct) => throw new NotSupportedException();
        public Task<TenantContext?> FindActiveByDomainAsync(string domain, CancellationToken ct) => throw new NotSupportedException();
        public Task<IReadOnlySet<string>> GetActiveOriginHostsAsync(CancellationToken ct) => throw new NotSupportedException();
        public Task<TenantContext?> FindActiveByWebsiteAsync(string host, CancellationToken ct) => throw new NotSupportedException();
        public void Evict(string apiKey, params string[] domainNames) { }
    }
}
