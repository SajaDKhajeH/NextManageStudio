using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.BasicInfo.Queries.GetItems;
using Studio.Application.Features.Items.Queries.GetItems;
using Studio.Application.Features.ProjectReturns;
using Studio.Application.Features.ProjectWorker.Command.ChangeStep;
using Studio.Application.Features.ProjectWorker.Queries.GetWorkerSteps;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Security;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// The customer SMS of a preparation step, through the real move command against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Everything is rolled back.
/// </summary>
public class StepSmsIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private sealed class Current : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId { get; set; }
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class Log : IProjectActivityLogger
    {
        public Task LogAsync(long projectId, string message, LogTypes logType, bool isSuccess, CancellationToken ct = default) => Task.CompletedTask;
    }

    private sealed class Steps(IStudioUnitOfWork uow, ICurrentUserService user) : ISender
    {
        public async Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => (TResponse)(object)await new GetWorkerStepsQueryHandler(uow, user).Handle((GetWorkerStepsQuery)(object)request, ct);
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Moves_queue_cancel_and_repeat_the_sms_and_one_waits_at_most()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var user = new Current();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        await using var outer = await uow.BeginTransactionAsync(default);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("step test", "09120000000", $"stp-{Guid.NewGuid():N}"[..20] + ".test", "step test", ""), default);
            Assert.True(created.Success, created.Message);
            var tenantId = created.Data.TenantId;
            uow.UseTenant(tenantId);
            var admin = await db.Set<User>().IgnoreQueryFilters().SingleAsync(x => x.TenantId == tenantId && x.UserName == "admin");
            (user.UserId, user.UserRoleId) = (admin.Id, (await db.Set<UserRole>().IgnoreQueryFilters().FirstAsync(x => x.UserId == admin.Id)).Id);

            foreach (var seeded in await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.DesignerSteps).ToListAsync())
                seeded.Active = false;
            // As in older studios: every step shares the base template.
            var shared = await db.Set<NotificationTemplate>().SingleAsync(x => x.Key == "DesignerStepChange" && x.IsBaseTemplate);
            Item NewStep(string title, short priority) => new()
            { CategoryId = (short)Categories.DesignerSteps, Title = title, Active = true, Priority = priority, NotificationTemplateId = shared.Id, CreatedById = admin.Id };
            Item first = NewStep("انتخاب طراح", 1), retouch = NewStep("روتوش", 2), approval = NewStep("تأیید مشتری", 3);
            var family = new Family
            {
                Title = "رضایی", Active = true, Address = "", CreatedById = admin.Id,
                Father = new Person { FirstName = "علی", LastName = "رضایی", Mobile = "09120000011", CreatedById = admin.Id }
            };
            db.AddRange(first, retouch, approval, family);
            await db.SaveChangesAsync();
            var status = await db.Set<ProjectStatus>().OrderBy(x => x.Priority).FirstAsync();
            var project = new Project { Code = "1", Title = "t", Description = "", FamilyId = family.Id, StatusId = status.Id, DesignerStepId = first.Id, CreatedById = admin.Id };
            db.Add(project);
            await db.SaveChangesAsync();

            async Task Settings(Item step, bool repeat)
            {
                db.ChangeTracker.Clear();
                var saved = await new StepSmsSettingsHandler(uow).Handle(new SaveStepSmsCommand
                { StepId = step.Id, Active = true, RepeatOnReentry = repeat, Text = "{{عنوان خانواده}}: {{مرحله جاری}}", SendToFather = true, SendToMother = true }, default);
                Assert.True(saved.Success, saved.Message);
            }
            async Task Move(Item? target)
            {
                db.ChangeTracker.Clear();
                var moved = await new ChangeProjectWorkerStepCommandHandler(uow, user, new Log(), new Steps(uow, user),
                        new ProjectReturnRecorder(new ProjectReturnStore(db), user), new StepSmsStager(uow))
                    .Handle(new() { Id = project.Id, TargetStepId = target?.Id ?? 0, Category = CheckListCategories.ProjectDesignerStep }, default);
                Assert.True(moved.Success, moved.Message);
            }
            async Task<List<NotificationSchedule>> Rows()
            {
                db.ChangeTracker.Clear();
                return await db.Set<NotificationSchedule>().AsNoTracking().Where(x => x.EntityId == project.Id && x.StepId != null).OrderBy(x => x.Id).ToListAsync();
            }
            async Task MarkSent()
                => await db.Set<NotificationSchedule>().Where(x => x.EntityId == project.Id && x.StepId != null && !x.Canceled && x.SentAt == null)
                    .ExecuteUpdateAsync(x => x.SetProperty(y => y.SentAt, DateTime.Now));

            // ---- settings: a step that shared the base template now has its own, the others stay off
            await Settings(approval, repeat: false);
            db.ChangeTracker.Clear();
            var templates = await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.DesignerSteps && x.Active)
                .OrderBy(x => x.Priority).Select(x => new { x.NotificationTemplateId, x.NotificationTemplate.Active }).ToListAsync();
            Assert.Equal([false, false, true], templates.Select(x => x.Active));
            Assert.Equal(templates[0].NotificationTemplateId, templates[1].NotificationTemplateId);
            var list = await new GetItemsQueryHandler(uow).Handle(new GetItemsQuery { Category = (short)Categories.DesignerSteps, PageIndex = 0, PageSize = 50, SearchText = "" }, default);
            Assert.Equal(first.Id, Assert.Single(list.Items, x => x.IsFirstStep).Id);

            // ---- silent step, then a step with an SMS
            await Move(retouch);
            Assert.Empty(await Rows());
            await Move(approval);
            var row = Assert.Single(await Rows());
            Assert.Equal((approval.Id, false, (DateTime?)null), (row.StepId!.Value, row.Canceled, row.SentAt));

            var (plan, reason) = await StepSmsDelivery.ResolveAsync(uow, row, default);
            Assert.Null(reason);
            Assert.Equal("رضایی: تأیید مشتری", plan.Text);
            Assert.Equal("09120000011", Assert.Single(plan.Persons).Person.Mobile);

            // ---- the database refuses a second waiting row
            db.Add(new NotificationSchedule(nameof(Project), project.Id, DateTime.Now, row.TemplateId) { StepId = approval.Id, OperationId = Guid.NewGuid(), CreatedById = admin.Id });
            var twice = await uow.SaveChangesAsync(default);
            Assert.Equal((false, ErrorType.Conflict), (twice.Success, twice.ErrorType));

            // ---- out in time: cancelled; in again: a new one
            await Move(retouch);
            Assert.True(Assert.Single(await Rows()).Canceled);
            await Move(approval);
            Assert.Single(await Rows(), x => !x.Canceled);

            // ---- sent: silent on the next entry, until the tick is on
            await MarkSent();
            await Move(retouch);
            await Move(approval);
            Assert.DoesNotContain(await Rows(), x => !x.Canceled && x.SentAt == null);
            await Settings(approval, repeat: true);
            await Move(retouch);
            await Move(approval);
            Assert.Single(await Rows(), x => !x.Canceled && x.SentAt == null);

            // ---- back to the free projects cancels too
            await Move(null);
            Assert.DoesNotContain(await Rows(), x => !x.Canceled && x.SentAt == null);
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
