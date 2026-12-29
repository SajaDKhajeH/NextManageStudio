using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.CustomerPanel;
using Studio.Application.Features.ProjectPhotos;
using Studio.Application.Features.Projects;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;
using static Studio.UnitTests.ProjectPhotos.ProjectPhotoRulesTests;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Project photos against a real SQL Server: limits, replacing, and who can reach which photo. The host is a dictionary.
/// Opt-in (<c>STUDIO_INTEGRATION_DB</c>); rolled back at the end.
/// </summary>
public class ProjectPhotoIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int Photo = 60_000, Thumb = 10_000;

    private sealed class Host : ITenantFileStorage
    {
        public readonly Dictionary<string, byte[]> Files = [];
        public readonly List<StorageConnection> Checked = [];
        public bool Down;

        private static string Key(StorageConnection c, string path) => $"{c.Host}{c.Root}/{path}";
        public Task<Result> CheckAsync(StorageConnection connection, CancellationToken ct)
        {
            Checked.Add(connection);
            return Task.FromResult(Down ? Result.Failed("down") : Result.Ok());
        }
        public Task<bool> WriteAsync(StorageConnection connection, string path, byte[] content, CancellationToken ct)
        {
            if (!Down)
                Files[Key(connection, path)] = content;
            return Task.FromResult(!Down);
        }
        public Task<byte[]> ReadAsync(StorageConnection connection, string path, bool cache, CancellationToken ct)
            => Task.FromResult(Files.GetValueOrDefault(Key(connection, path))!);
        public Task<bool> DeleteAsync(StorageConnection connection, string path, CancellationToken ct)
        {
            if (!Down)
                Files.Remove(Key(connection, path));
            return Task.FromResult(!Down);
        }
    }

    private sealed class Secrets : IStorageSecretProtector
    {
        public string Protect(string password) => "enc:" + password;
        public string Unprotect(string protectedPassword) => protectedPassword[4..];
    }

    private sealed class Admin : ICurrentUserService
    {
        public long UserId => 1;
        public long UserRoleId => 0;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("");
    }

    [Fact]
    public async Task Photos_stay_inside_their_studio_family_and_limits()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        await using var db = CustomerPanelIntegrationTests.Db();
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var (store, host, secrets) = (new ProjectPhotoStore(db), new Host(), new Secrets());
            var (one, father, family) = await CustomerPanelIntegrationTests.SeedAsync(db, uow, $"p1-{Guid.NewGuid():N}"[..20] + ".test");
            var (two, otherFather, _) = await CustomerPanelIntegrationTests.SeedAsync(db, uow, $"p2-{Guid.NewGuid():N}"[..20] + ".test");

            // ── The platform admin gives each studio its own host ──
            var save = new SaveTenantStorageCommandHandler(uow, store, host, secrets, TimeProvider.System);
            SaveTenantStorageCommand Place(int tenant, string user, string? password = "pw", string name = "ftp.host.ir", bool moved = false)
                => new(tenant, name, 21, user, password!, "", true, 1, 100, moved);
            Assert.Equal(SaveTenantStorageCommandHandler.PasswordNeeded, (await save.Handle(Place(one, "studio1", password: null), default)).Message);
            Assert.True((await save.Handle(Place(one, "studio1"), default)).Success);
            Assert.Equal(SaveTenantStorageCommandHandler.AccountTaken, (await save.Handle(Place(two, "studio1", name: "FTP.host.ir"), default)).Message);
            Assert.True((await save.Handle(Place(two, "studio2"), default)).Success);
            Assert.True((await save.Handle(Place(two, "studio2", password: null), default)).Success); // keeps the password, no new check
            Assert.Equal(2, host.Checked.Count);
            Assert.Equal("enc:pw", (await store.StorageAsync(default))!.PasswordProtected);

            uow.UseTenant(one);
            var project = await db.Set<Project>().Where(x => x.FamilyId == family).Select(x => x.Id).SingleAsync();
            var access = new ProjectAccessService(uow, new Admin());
            UploadProjectPhotoCommandHandler Uploader(int tenant)
                => new(uow, store, access, host, secrets, new Admin(), new CustomerPanelIntegrationTests.Tenant(tenant), TimeProvider.System);
            Task<Result<ProjectPhotoDto>> Upload(string name, bool replace = false, int bytes = Photo)
                => Uploader(one).Handle(new UploadProjectPhotoCommand(project, name, replace, Jpeg(2000, 1300, bytes), Jpeg(400, 260, Thumb)), default);

            // ── Off until the module is switched on ──
            Assert.Equal(ErrorType.Forbidden, (await Upload("0012.jpg")).ErrorType);
            db.Add(new TenantFeature { Key = TenantFeatureKeys.PhotoUpload, Enabled = true, UpdatedAtUtc = DateTime.UtcNow });
            await db.SaveChangesAsync();

            var first = await Upload("0012.jpg");
            Assert.True(first.Success, first.Message);
            Assert.Equal(("0012", 2000, "none"), (first.Data.Code, first.Data.Width, first.Data.Decision));
            Assert.Equal(2, host.Files.Count);
            Assert.All(host.Files.Keys, k => Assert.StartsWith($"ftp.host.ir/studio-{one}/{project}/", k));

            // ── Limits ──
            Assert.Equal(ProjectPhotoRules.TooLarge(100 * 1024), (await Upload("big.jpg", bytes: 100 * 1024 + 1)).Message);
            Assert.Equal(UploadProjectPhotoCommandHandler.CodeTaken, (await Upload("0012.JPG")).Message);
            for (var i = 0; i < 13; i++) // 14 photos of 70,000 bytes fit in 1 MB
                Assert.True((await Upload($"fill-{i}.jpg")).Success);
            Assert.Equal(UploadProjectPhotoCommandHandler.QuotaFull, (await Upload("last.jpg")).Message);
            Assert.True((await Upload("0012.jpg", replace: true)).Success); // the same space again
            Assert.Equal(14 * 70_000, await store.UsedBytesAsync(default));
            Assert.Equal(28, host.Files.Count);

            // ── A host that does not answer leaves nothing behind ──
            var delete = new DeleteProjectPhotosCommandHandler(uow, store, access, host, secrets);
            var fills = (await store.OfProjectAsync(project, default)).Where(x => x.Code != "0012" && x.Code != "fill-0").Select(x => x.Id).ToList();
            Assert.True((await delete.Handle(new DeleteProjectPhotosCommand(project, fills), default)).Success);
            host.Down = true;
            Assert.Equal(UploadProjectPhotoCommandHandler.HostFailed, (await Upload("new.jpg")).Message);
            Assert.Equal(UploadProjectPhotoCommandHandler.HostFailed, (await Upload("0012.jpg", replace: true)).Message);
            Assert.False((await delete.Handle(new DeleteProjectPhotosCommand(project, [first.Data.Id]), default)).Success);
            host.Down = false;
            Assert.Equal((2, 2 * 70_000), (await store.CountAsync(default), await store.UsedBytesAsync(default)));

            // ── The other studio ──
            var photoId = (await store.FindByCodeAsync(project, "0012", default))!.Id;
            uow.UseTenant(two);
            Assert.Empty(await store.OfProjectAsync(project, default));
            Assert.Null(await new GetProjectPhotoImageQueryHandler(store, access, host, secrets).Handle(new GetProjectPhotoImageQuery(photoId, true), default));
            Assert.Equal(ErrorType.NotFound, (await Uploader(two).Handle(new UploadProjectPhotoCommand(project, "x.jpg", false, Jpeg(10, 10), Jpeg(10, 10)), default)).ErrorType);
            Assert.False((await delete.Handle(new DeleteProjectPhotosCommand(project, [photoId]), default)).Success);
            Assert.Null(await Image(otherFather, photoId));
            uow.UseTenant(one);

            // ── The customer: only their own, and nothing while they must settle ──
            Task<byte[]> Image(long person, long id)
                => new GetCustomerPhotoImageQueryHandler(uow, store, new CustomerPanelIntegrationTests.Customer(person), host, secrets).Handle(new GetCustomerPhotoImageQuery(id, true), default);
            async Task<List<CustomerProjectPhotosDto>> Gallery(long person)
                => (await new GetCustomerPhotosQueryHandler(uow, store, new CustomerPanelIntegrationTests.Customer(person)).Handle(new GetCustomerPhotosQuery(), default)).Data;
            async Task<CustomerPanelDto> Panel()
                => (await new GetCustomerPanelQueryHandler(uow, new CustomerPanelIntegrationTests.Customer(father), new CustomerPanelIntegrationTests.Tenant(one), TimeProvider.System, store)
                    .Handle(new GetCustomerPanelQuery(), default)).Data;
            Task<Result> Decide(long person, params PhotoDecisionItem[] items)
                => new SavePhotoDecisionsCommandHandler(uow, store, new CustomerPanelIntegrationTests.Customer(person), TimeProvider.System)
                    .Handle(new SavePhotoDecisionsCommand(project, [.. items]), default);

            var neighbour = new Family { Title = "دیگری", Active = true, Address = "", CreatedById = 1,
                Father = new Person { FirstName = "رضا", LastName = "کریمی", Mobile = "09129999999", CreatedById = 1 } };
            db.Add(neighbour);
            await db.SaveChangesAsync();

            var photos = Assert.Single(await Gallery(father)).Photos;
            Assert.Equal(["0012", "fill-0"], photos.Select(x => x.Code));
            Assert.Equal(Photo, (await Image(father, photoId)).Length);
            Assert.Equal(2, Assert.Single((await Panel()).Projects).PhotoCount);
            Assert.Empty(await Gallery(neighbour.FatherId!.Value));
            Assert.Null(await Image(neighbour.FatherId.Value, photoId));
            Assert.False((await Decide(neighbour.FatherId.Value, new PhotoDecisionItem(photoId, true, "", photos[0].Version))).Success);

            Assert.True((await Decide(father, new(photos[0].Id, true, "", photos[0].Version), new(photos[1].Id, false, " نور کمتر ", photos[1].Version))).Success);
            var staff = (await new GetProjectPhotosQueryHandler(uow, store, access).Handle(new GetProjectPhotosQuery(project), default)).Data;
            Assert.Equal([("approved", null), ("changes", "نور کمتر")], staff.Photos.Select(x => (x.Decision, (string?)x.Note)));

            // A replaced photo waits for a new answer, and an answer to the old version is refused.
            await Task.Delay(5);
            Assert.Equal("none", (await Upload("0012.jpg", replace: true)).Data.Decision);
            Assert.Equal(ErrorType.Conflict, (await Decide(father, new PhotoDecisionItem(photos[0].Id, true, "", photos[0].Version))).ErrorType);

            await db.Set<Family>().Where(x => x.Id == family).ExecuteUpdateAsync(s => s.SetProperty(x => x.RequireSettlementForMediaApproval, true));
            Assert.Empty(await Gallery(father));
            Assert.Null(await Image(father, photoId));
            Assert.False((await Decide(father, new PhotoDecisionItem(photoId, true, "", 0))).Success);
            var locked = await Panel();
            Assert.Equal((true, 0), (locked.PhotosLocked, locked.Projects.Single().PhotoCount));

            db.Add(new Transaction { FamilyId = family, PayRegard = PayRegards.CustomerPay, BesPrice = 6_000, Date = "1405/10/01", MiladiDate = DateTime.Now, Description = "", PriceUnit = "", CreatedById = 1 });
            await db.SaveChangesAsync();
            Assert.Equal(2, Assert.Single(await Gallery(father)).Photos.Count);
            Assert.NotNull(await Image(father, photoId));
            Assert.False((await Panel()).PhotosLocked);

            // ── Moving to another host needs a word from the admin ──
            Assert.Equal(ErrorType.Conflict, (await save.Handle(Place(one, "studio1", name: "new.host.ir"), default)).ErrorType);
            Assert.True((await save.Handle(Place(one, "studio1", name: "new.host.ir", moved: true), default)).Success);
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }
}
