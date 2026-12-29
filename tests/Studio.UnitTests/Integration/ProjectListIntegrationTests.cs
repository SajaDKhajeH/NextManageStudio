using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Features.Projects.Queries.GetAllProjectsWithDetail;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The project board / list query against a real SQL Server (opt-in: <c>STUDIO_INTEGRATION_DB</c>, all migrations
/// applied). Seeds a throw-away tenant inside the test's own transaction and rolls it back.
/// </summary>
public class ProjectListIntegrationTests
{
    private sealed class NoProfileAccess : Studio.Application.Features.CustomerProfile.ICustomerProfileAccess
    {
        public Task<bool> CanViewAsync(CancellationToken ct) => Task.FromResult(false);
    }

    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Fact]
    public async Task Filters_paging_and_sorts_return_the_right_projects()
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
                new CreateTenantCommand("list test", "09120000000", $"lst-{Guid.NewGuid():N}"[..20] + ".test", "list test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);

            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            var leaver = new User { FirstName = "رفته", LastName = "کارمند", UserName = "leaver", Password = "x", Mobile = "09120000001", CreatedById = admin.Id };
            Item NewItem(Categories category, string title) => new() { CategoryId = (short)category, Title = title, Active = true, CreatedById = admin.Id };
            var hall = NewItem(Categories.Hall, "سالن");
            var location = NewItem(Categories.Location, "لوکیشن");
            var family = new Family { Title = "خانواده", Active = true, Address = "", CreatedById = admin.Id };
            db.AddRange(leaver, hall, location, family);
            await db.SaveChangesAsync();
            var status = await db.Set<ProjectStatus>().FirstAsync();

            ProjectTime Time(string date) => new()
            {
                Date = date, LocationId = location.Id, HallId = hall.Id, CreatedById = admin.Id, TenantId = tenantId,
                Photos = new List<ProjectPhoto>(), Videos = new List<ProjectVideo>(), Albums = new List<ProjectAlbum>()
            };
            Project NewProject(string code, long creatorId, int day, params ProjectTime[] times) => new()
            {
                Code = code, Title = code, Description = "", FamilyId = family.Id, StatusId = status.Id,
                CreatedById = creatorId, CreationTime = new DateTime(2026, 1, day), ProjectTimes = times.ToList()
            };

            // p1: photo work without a retoucher · p2: retoucher assigned, video work without an editor
            // p3: two sessions around the range, none inside it · p4: registered by a user who is deleted afterwards
            var photoTime = Time("1405/01/10");
            photoTime.PhotosActive = true;
            var assignedTime = Time("1405/02/10");
            assignedTime.PhotosActive = true;
            assignedTime.Photos.Add(new ProjectPhoto { DesignerId = admin.Id, CreatedById = admin.Id, TenantId = tenantId });
            assignedTime.VideosActive = true;
            db.AddRange(
                NewProject("p1", admin.Id, 1, photoTime),
                NewProject("p2", admin.Id, 2, assignedTime),
                NewProject("p3", admin.Id, 3, Time("1405/01/01"), Time("1405/03/01")),
                NewProject("p4", leaver.Id, 4, Time("1405/02/20")));
            await db.SaveChangesAsync();
            leaver.Deleted = true;
            await db.SaveChangesAsync();
            db.ChangeTracker.Clear();

            var handler = new GetAllProjectsWithDetailQueryHandler(uow, new NoProfileAccess(), new Studio.Infrastructure.Persistence.Repositories.ProjectReturnStore(db));
            async Task<(int Count, string Codes, List<GetAllProjectsWithDetailItem> Items)> Run(GetAllProjectsWithDetailQuery query)
            {
                var result = await handler.Handle(query, default);
                Assert.True(result.Success, result.Message);
                return (result.Data.Count, string.Join(",", result.Data.Projects.Select(x => x.Code)), result.Data.Projects);
            }

            var all = await Run(new());
            Assert.Equal((4, "p4,p3,p2,p1"), (all.Count, all.Codes));
            Assert.Equal("رفته کارمند", all.Items[0].Creator); // a deleted creator no longer hides the project

            var page = await Run(new() { Skip = 1, Take = 2 });
            Assert.Equal((4, "p3,p2"), (page.Count, page.Codes));

            Assert.Equal("p4,p2", (await Run(new() { StartDate = "1405/02/01", EndDate = "1405/02/29" })).Codes);
            Assert.Equal("p4,p3,p2", (await Run(new() { StartDate = "۱۴۰۵/۲/۱" })).Codes); // Persian digits, no padding
            Assert.Equal("p3,p1", (await Run(new() { EndDate = "1405/01/31" })).Codes);
            Assert.False((await handler.Handle(new() { StartDate = "abc" }, default)).Success);

            Assert.Equal("p1", (await Run(new() { MissingAssignment = "photo" })).Codes);
            Assert.Equal("p2", (await Run(new() { MissingAssignment = "video" })).Codes);
            Assert.Equal(0, (await Run(new() { MissingAssignment = "album" })).Count);

            foreach (var sort in new[] { "asc", "debt", "lastactivity" })
                Assert.Equal(4, (await Run(new() { SortBy = sort, Take = 10 })).Items.Count);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
