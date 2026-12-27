using Microsoft.EntityFrameworkCore;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Features.Site.Public;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Constants;
using Studio.UnitTests.Tenancy;
using static Studio.UnitTests.Integration.SiteHoldIntegrationTests;
using Tenant = Studio.UnitTests.Integration.SiteHoldIntegrationTests.Tenant;

namespace Studio.UnitTests.Integration;

/// <summary>
/// <c>Tenant.BookingUrl</c> on a real SQL Server (opt-in, <c>STUDIO_INTEGRATION_DB</c>, a throwaway database: it creates its own
/// studios and leaves them): what the studio's own website is told, and that no booking website stops at the migration.
/// </summary>
[Collection("SiteIntegration")]
public class BookingAddressIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Theory]
    [InlineData("book.{0}", true, true, "https://book.{0}")]
    [InlineData("https://www.book.{0}/start?x=1", true, true, "https://www.book.{0}")]
    [InlineData("book.{0}", false, true, null)]  // the platform took the module away
    [InlineData("book.{0}", true, false, null)]  // the studio closed its booking website
    [InlineData("book.{0}", true, null, null)]   // never set up
    [InlineData("-", true, true, null)]
    [InlineData("", true, true, null)]
    public async Task The_address_is_given_only_while_customers_can_book_there(string stored, bool hasModule, bool? isOpen, string? expected)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var host = $"{Guid.NewGuid():N}"[..12] + ".test";
        var tenant = await NewStudioAsync(host, string.Format(stored, host));
        await NewStudioAsync("other-" + host, "book.other-" + host);
        await using var uow = NewUow(tenant);
        uow.TenantFeatures.Add(new TenantFeature { TenantId = tenant.CurrentTenant.TenantId, Key = TenantFeatureKeys.BookingWebsite, Enabled = hasModule, UpdatedAtUtc = DateTime.UtcNow });
        var profile = await uow.SiteProfiles.SingleAsync(x => x.TenantId == tenant.CurrentTenant.TenantId); // made with the studio
        if (isOpen is { } open) profile.Enabled = open;
        else uow.SiteProfiles.Remove(profile);
        var saved = await uow.SaveChangesAsync(default);
        Assert.True(saved.Success, saved.Message);

        var result = await new GetBookingAddressQueryHandler(uow, tenant).Handle(new GetBookingAddressQuery(), default);

        Assert.True(result.Success);
        Assert.Equal(expected is null ? null : string.Format(expected, host), result.Data.Url);
    }

    /// <summary>In a database of its own, because it goes back to the version before.</summary>
    [Fact]
    public async Task The_migration_keeps_every_booking_website_reachable_and_touches_nothing_else()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = $"studio_booking_{Guid.NewGuid():N}" };
        await using var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(connection.ConnectionString, o => o.CommandTimeout(120)).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        try
        {
            var migrator = db.GetService<IMigrator>();
            var all = db.Database.GetMigrations().ToList();
            var added = all.FindIndex(x => x.EndsWith("_TenantBookingUrl", StringComparison.Ordinal));
            await migrator.MigrateAsync(all[added - 1]);
            await db.Database.ExecuteSqlRawAsync("""
                INSERT base.Tenant (ApiKey,FullName,Mobile,WebsiteUrl,DomainName,BusinessName,Active,Address) VALUES
                    ('k1',N'x','0912',N' https://book.one.test ','one.test',N'on',1,''), ('k2',N'x','0912',N'book.two.test','two.test',N'off',1,''),
                    ('k3',N'x','0912',N'three-studio.test','three.test',N'without',1,''), ('k4',N'x','0912',N'-','four.test',N'none',1,'');
                INSERT base.TenantFeature (TenantId,[Key],Enabled,UpdatedAtUtc)
                    SELECT Id, N'booking-website', CASE ApiKey WHEN 'k2' THEN 0 ELSE 1 END, SYSUTCDATETIME() FROM base.Tenant WHERE ApiKey IN ('k1','k2','k4');
                INSERT base.TenantFeature (TenantId,[Key],Enabled,UpdatedAtUtc) SELECT Id, N'survey', 1, SYSUTCDATETIME() FROM base.Tenant WHERE ApiKey = 'k3';
                """);

            await migrator.MigrateAsync();

            var rows = await db.Set<Studio.Domain.Entities.Tenant>().AsNoTracking().Where(x => x.ApiKey.StartsWith("k") && x.ApiKey.Length == 2).OrderBy(x => x.ApiKey)
                .Select(x => new { x.BookingUrl, x.WebsiteUrl }).ToListAsync();
            Assert.Equal(["https://book.one.test", "book.two.test", null, null], rows.Select(x => x.BookingUrl));
            Assert.Equal([" https://book.one.test ", "book.two.test", "three-studio.test", "-"], rows.Select(x => x.WebsiteUrl));
        }
        finally
        {
            await db.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<Tenant> NewStudioAsync(string domain, string booking)
    {
        await using var db = new StudioDbContext(new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var created = await new CreateTenantCommandHandler(new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance), new Pbkdf2PasswordHasher())
            .Handle(new CreateTenantCommand("booking test", "09120000000", domain, "booking test", "https://own." + domain, BookingUrl: booking), default);
        Assert.True(created.Success, created.Message);
        return new Tenant(created.Data.TenantId);
    }
}
