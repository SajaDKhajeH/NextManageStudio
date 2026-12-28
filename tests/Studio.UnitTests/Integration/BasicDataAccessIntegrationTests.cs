using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Items.Commands.CreateItem;
using Studio.Application.Features.Items.Queries.GetAllItems;
using Studio.Application.Features.Permissions.Queries.CanOpenPage;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Permissions;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The «اطلاعات پایه» grant and what its holder can then pick from, against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Seeds a throw-away tenant and rolls everything back.
/// </summary>
public class BasicDataAccessIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Current : ICurrentUserService
    {
        public long UserId { get; set; } = 1;
        public long UserRoleId { get; set; }
        public Roles Role { get; set; } = Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    [Fact]
    public async Task A_secretary_needs_the_grant_and_sees_the_project_type_they_create()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped
        var me = new Current();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options, me, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("basic data", "09120000000", $"bd-{Guid.NewGuid():N}"[..20] + ".test", "basic data", ""), default);
            Assert.True(created.Success, created.Message);
            uow.UseTenant(created.Data.TenantId);

            var user = new User { FirstName = "sara", LastName = "تست", UserName = "sara", Password = "x", Active = true };
            var secretary = new UserRole { User = user, RoleId = (byte)Roles.Secretary, Active = true };
            db.Add(secretary);
            await db.SaveChangesAsync();

            var pages = new CanOpenPageQueryHandler(uow, me);
            Assert.True(await pages.Handle(new(Pages.BasicData), default)); // an admin needs no grant

            (me.UserId, me.UserRoleId, me.Role) = (user.Id, secretary.Id, Roles.Secretary);
            Assert.False(await pages.Handle(new(Pages.BasicData), default));
            db.Add(new Permission { PageId = (short)Pages.Family, UserRoleId = secretary.Id });
            await db.SaveChangesAsync();
            Assert.False(await pages.Handle(new(Pages.BasicData), default)); // another page is not this one
            db.Add(new Permission { PageId = (short)Pages.BasicData, UserRoleId = secretary.Id });
            await db.SaveChangesAsync();
            Assert.True(await pages.Handle(new(Pages.BasicData), default));

            var item = await new CreateItemCommandHandler(uow, me).Handle(
                new CreateItemCommand("نوع تازه", (short)Categories.ProjectType, true, 0, null!, false), default);
            Assert.True(item.Success, item.Message);
            var visible = await new GetAllItemsQueryHandler(uow, me).Handle(
                new GetAllItemsQuery { CategoryId = (short)Categories.ProjectType }, default);
            Assert.Equal(item.Data, Assert.Single(visible).Id); // the other types stay hidden: only the new one was granted

            var bank = await new CreateItemCommandHandler(uow, me).Handle(
                new CreateItemCommand("صندوق", (short)Categories.FundAndBank, true, 0, null!, false), default);
            Assert.True(bank.Success, bank.Message);
            // Quick-add goes after the items the studio already has, so the default choice of the list stays.
            var payTypes = new GetAllItemsQuery { CategoryId = (short)Categories.PayType };
            var before = await new GetAllItemsQueryHandler(uow, me).Handle(payTypes, default);
            var added = await new CreateItemCommandHandler(uow, me).Handle(
                new CreateItemCommand("رمز ارز", (short)Categories.PayType, true, 0, null!, false, AppendLast: true), default);
            Assert.True(added.Success, added.Message);
            var after = await new GetAllItemsQueryHandler(uow, me).Handle(payTypes, default);
            Assert.Equal([.. before.Select(x => x.Id), added.Data], after.Select(x => x.Id));

            Assert.Equal(1, await db.Set<DataPermission>().CountAsync(x => x.UserRoleId == secretary.Id));
        }
        finally
        {
            await outer.RollbackAsync(default);
        }
    }
}
