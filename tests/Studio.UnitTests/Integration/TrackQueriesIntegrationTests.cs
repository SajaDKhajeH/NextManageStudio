using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Tracks.Queries.GetMyFollowupsForCurrentUser;
using Studio.Application.Features.Tracks.Queries.GetOpenTrackListByFamilyId;
using Studio.Application.Features.Tracks.Queries.GetTrackGrid;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// APP-402, opt-in (STUDIO_INTEGRATION_DB), read-only: the track queries translate to SQL (no client evaluation) and
/// page on the server — the grid's count matches the tenant's tracks without filters.
/// </summary>
public class TrackQueriesIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int TenantId = 2;

    private static (StudioDbContext Db, StudioUnitOfWork Uow) Open()
    {
        var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, new Tenant(TenantId));
        return (db, new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance));
    }

    [Fact]
    public async Task Grid_filters_and_pages_in_sql()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (db, uow) = Open();
        await using var _ = db;

        var all = await db.Set<Studio.Domain.Entities.Track>().CountAsync();
        var page = await new GetTrackGridQueryHandler(uow).Handle(new GetTrackGridQuery { page = 1, perPage = 2 }, default);
        var searched = await new GetTrackGridQueryHandler(uow).Handle(
            new GetTrackGridQuery { searchText = "x", fromDate = "1400/01/01", toDate = "1499/12/29", LastTrackBy = "1" }, default);

        Assert.Equal(all, page.TotalCount);
        Assert.True(page.Items.Count() <= 2);
        Assert.NotNull(searched.Items);
    }

    [Fact]
    public async Task Followups_and_open_tracks_translate()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;
        var (db, uow) = Open();
        await using var _ = db;

        var followups = await new GetMyFollowupsForCurrentUserQueryHandler(uow, new User(1)).Handle(new GetMyFollowupsForCurrentUserQuery(), default);
        var familyId = await db.Set<Studio.Domain.Entities.Track>().Select(x => x.FamilyId).FirstOrDefaultAsync();
        var open = await new GetOpenTrackListByFamilyIdQueryHandler(uow).Handle(new GetOpenTrackListByFamilyIdQuery(familyId.ToString()), default);

        Assert.True(followups.Success, followups.Message);
        Assert.True(open.Success || familyId == 0, open.Message);
    }

    private sealed class Tenant(int id) : ICurrentTenantService
    {
        public TenantContext CurrentTenant { get; } = new() { TenantId = id };
    }

    private sealed class User(long id) : ICurrentUserService
    {
        public long UserId => id;
        public long UserRoleId => 0;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("test");
    }
}
