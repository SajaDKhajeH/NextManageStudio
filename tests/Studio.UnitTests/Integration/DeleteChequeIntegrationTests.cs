using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Cheques.Commands.DeleteCheque;
using Studio.Application.Features.Schedules.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Cheques;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Interceptors;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// Deleting a cheque against a real SQL Server: soft delete, history row and payment reversal in one save.
/// Opt-in like the other integration tests (<c>STUDIO_INTEGRATION_DB</c>); it creates and drops its own database.
/// </summary>
public class DeleteChequeIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int Tenant = 1;

    private sealed class Tenancy : ICurrentTenantService
    {
        public TenantContext CurrentTenant => new() { TenantId = Tenant };
    }

    private sealed class Admin : ICurrentUserService
    {
        public long UserId => 1;
        public long UserRoleId => 1;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult("admin");
    }

    private sealed class NoNotifications : IScheduleNotifications
    {
        public Task<IReadOnlyList<ScheduleNotificationSnapshot>> CaptureSchedulesAsync(IReadOnlyCollection<long> scheduleIds, CancellationToken ct)
            => Task.FromResult<IReadOnlyList<ScheduleNotificationSnapshot>>([]);
        public Task StageAsync(IReadOnlyList<ScheduleNotificationSnapshot> before,
            IReadOnlyList<ScheduleNotificationSnapshot> after, Guid operationId, CancellationToken ct) => Task.CompletedTask;
        public void DiscardOperation(Guid operationId) { }
    }

    private static StudioUnitOfWork Open(string connection, out StudioDbContext context)
    {
        // Same soft-delete interceptor as the application: a hard delete must not slip through the test.
        var options = new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(connection)
            .AddInterceptors(new SoftDeleteInterceptor(new Admin())).Options;
        context = new StudioDbContext(options, new Admin(), new Tenancy());
        return new StudioUnitOfWork(context, NullLogger<StudioUnitOfWork>.Instance);
    }

    [Fact]
    public async Task Pending_cheque_is_soft_deleted_and_its_payment_reversed()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        var db = "StudioChqDel_" + Guid.NewGuid().ToString("N")[..8];
        var connection = new Microsoft.Data.SqlClient.SqlConnectionStringBuilder(ConnectionString) { InitialCatalog = db }.ConnectionString;
        await using var seedUow = Open(connection, out var ctx);
        try
        {
            await ctx.Database.MigrateAsync();
            var chequeId = await Seed(ctx);

            await using (var uow = Open(connection, out _))
            {
                var result = await new DeleteChequeCommandHandler(uow, new Tenancy(), new NoNotifications(), new Admin())
                    .Handle(new DeleteChequeCommand { ChequeId = chequeId, ExpectedVersion = 1, Reason = "ثبت اشتباه" }, default);
                Assert.True(result.Success, result.Message);
            }

            await using var check = Open(connection, out var read);
            var cheque = await read.Set<Cheque>().IgnoreQueryFilters().SingleAsync(x => x.Id == chequeId);
            Assert.True(cheque.Deleted);
            Assert.Equal(1, cheque.DeletedById);
            Assert.NotNull(cheque.DeletedTime);
            Assert.Equal(2, cheque.Version);
            Assert.NotNull(cheque.ReversalTransactionId);
            var history = await read.Set<ChequeHistory>().SingleAsync(x => x.ChequeId == chequeId);
            Assert.Equal(ChequeHistoryActions.Delete, history.Action);
            Assert.Equal(2, await read.Set<Transaction>().CountAsync(x => x.IsVoided));
        }
        finally
        {
            await ctx.Database.EnsureDeletedAsync();
        }
    }

    private static async Task<long> Seed(StudioDbContext ctx)
    {
        var father = new Person { TenantId = Tenant, CreatedById = 1, FirstName = "علی", LastName = "تست", Mobile = "09120000001", Gender = Gender.Male };
        ctx.Add(father);
        await ctx.SaveChangesAsync();
        var family = new Family { TenantId = Tenant, CreatedById = 1, Title = "خانواده تست", Active = true, Address = "x", FatherId = father.Id };
        ctx.Add(family);
        await ctx.SaveChangesAsync();

        var payment = new Transaction
        {
            TenantId = Tenant, CreatedById = 1, FamilyId = family.Id, PayRegard = PayRegards.CustomerPay, BesPrice = 1_000,
            Date = "1405/01/10", MiladiDate = new DateTime(2026, 3, 30), PriceUnit = "IRT"
        };
        var cheque = new Cheque
        {
            TenantId = Tenant, CreatedById = 1, FamilyId = family.Id, Amount = 1_000, CheckNumber = "111", BankName = "ملت",
            OwnerName = "علی تست", DueDate = "1405/02/01", ReceivedDate = "1405/01/10", ReceivedTime = "10:00", BatchId = Guid.NewGuid()
        };
        Assert.True(cheque.TryRecordPayment(payment));
        ctx.Add(cheque);
        await ctx.SaveChangesAsync();
        return cheque.Id;
    }
}
