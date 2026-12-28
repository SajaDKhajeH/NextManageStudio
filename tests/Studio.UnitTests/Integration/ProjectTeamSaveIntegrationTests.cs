using MediatR;
using Microsoft.EntityFrameworkCore;
using Microsoft.Extensions.Logging.Abstractions;
using Studio.Application.Common.Interfaces;
using Studio.Application.Common.Interfaces.Logging;
using Studio.Application.Features.Execution;
using Studio.Application.Features.Projects;
using Studio.Application.Features.Projects.Commands.AttachScheduleToProject;
using Studio.Application.Features.Projects.Commands.ChangeProjectStatus;
using Studio.Application.Features.Projects.Commands.CreateProject;
using Studio.Application.Features.Projects.Commands.Shared;
using Studio.Application.Features.Projects.Commands.UpdateProject;
using Studio.Application.Features.Projects.Notifications;
using Studio.Application.Features.Projects.Queries.GetProject;
using Studio.Application.Features.Settings.StudioSettings;
using Studio.Application.Features.Tenants.Commands.CreateTenant;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.Domain.Events;
using Studio.Domain.ValueObjects;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Context;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.Infrastructure.Services.Export;
using Studio.Infrastructure.Services.Security;
using Studio.Shared.Constants;
using Studio.Shared.Tenancy;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// A project save keeps the team rows the form could not show, against a real SQL Server (opt-in:
/// <c>STUDIO_INTEGRATION_DB</c>, all migrations applied). Seeds a throw-away tenant and rolls everything back.
/// </summary>
public class ProjectTeamSaveIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const string Day = "1404/02/10";

    private sealed class Admin : ICurrentUserService
    {
        public long UserId { get; set; }
        public long UserRoleId => 0;
        public Roles Role => Roles.Admin;
        public bool IsStaffTeam => true;
        public Task<string> GetFullNameAsync(CancellationToken ct) => Task.FromResult(string.Empty);
    }

    private sealed class Tenant : ICurrentTenantService
    {
        public int Id { get; set; }
        public TenantContext CurrentTenant => new() { TenantId = Id };
    }

    private sealed class NoEvents : IDomainEventDispatcher
    {
        public Task DispatchEventsAsync(IEnumerable<IDomainEvent> domainEvents, CancellationToken ct) => Task.CompletedTask;
    }

    private sealed class Toman : ISender
    {
        public Task<TResponse> Send<TResponse>(IRequest<TResponse> request, CancellationToken ct = default)
            => Task.FromResult((TResponse)(object)"1");
        public Task Send<TRequest>(TRequest request, CancellationToken ct = default) where TRequest : IRequest => throw new NotSupportedException();
        public Task<object?> Send(object request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<TResponse> CreateStream<TResponse>(IStreamRequest<TResponse> request, CancellationToken ct = default) => throw new NotSupportedException();
        public IAsyncEnumerable<object?> CreateStream(object request, CancellationToken ct = default) => throw new NotSupportedException();
    }

    [Fact]
    public async Task Save_keeps_deactivated_deleted_and_hidden_team_rows()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var user = new Admin { UserId = 1 };
        var tenant = new Tenant();
        await using var db = new StudioDbContext(
            new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
            user, TestStudioDbContext.NoTenantService);
        var uow = new StudioUnitOfWork(db, NullLogger<StudioUnitOfWork>.Instance);
        var ct = CancellationToken.None;

        await using var outer = await uow.BeginTransactionAsync(ct);
        try
        {
            var created = await new CreateTenantCommandHandler(uow, new Pbkdf2PasswordHasher()).Handle(
                new CreateTenantCommand("team test", "09120000000", $"tea-{Guid.NewGuid():N}"[..20] + ".test", "team test", ""), ct);
            Assert.True(created.Success, created.Message);
            tenant.Id = created.Data.TenantId;
            uow.UseTenant(tenant.Id);
            user.UserId = (await db.Set<User>().SingleAsync(x => x.UserName == "admin")).Id;

            Item NewItem(Categories category, string title, long? parentId = null)
                => new() { CategoryId = (short)category, Title = title, Active = true, ParentId = parentId };
            var location = NewItem(Categories.Location, "شعبه");
            db.Add(location);
            await db.SaveChangesAsync();
            var hall = NewItem(Categories.Hall, "A", location.Id);
            var family = new Family { Title = "خانواده", Active = true, Address = "" };
            UserRole Person(string name, Roles role) => new()
            {
                RoleId = (byte)role, Active = true,
                User = new User { FirstName = name, LastName = "تست", UserName = name, Password = "x", Active = true }
            };
            var active = Person("active", Roles.Photographer);
            var deactivated = Person("deactivated", Roles.Photographer);
            var deleted = Person("deleted", Roles.Videographer);
            var hidden = Person("hidden", Roles.Designer);
            db.AddRange(hall, family, active, deactivated, deleted, hidden);
            await db.SaveChangesAsync();
            var typeId = await db.Set<Item>().Where(x => x.CategoryId == (short)Categories.ProjectType).Select(x => x.Id).FirstAsync();

            var notifications = new ProjectNotifications(uow);
            var access = new ProjectAccessService(uow, user);
            ProjectBeneficiaryModel Member(UserRole of, decimal fee, long? id = null)
                => new() { Id = id, Beneficiary = new() { Id = of.UserId }, Role = new() { Id = of.RoleId }, Fee = fee };
            ProjectTimeModel Time(long? id, List<long>? removed, params ProjectBeneficiaryModel[] team) => new()
            {
                Id = id, Date = Day, Time = "10:00", Location = new() { Id = location.Id }, Hall = new() { Id = hall.Id },
                StaffsActive = true, Team = [.. team], RemovedTeamIds = removed!, Equipments = [], Photos = [], Videos = [], Albums = []
            };
            db.ChangeTracker.Clear();
            var project = await new CreateProjectCommandHandler(uow, new Toman(), new NoEvents(), tenant, access, notifications, user)
                .Handle(new CreateProjectCommand
                {
                    ProjectCode = "T-1", ProjectTypeIds = [typeId], FamilyId = family.Id, Description = "",
                    ProjectTimes = [Time(null, null, Member(active, 100), Member(deactivated, 200), Member(deleted, 300), Member(hidden, 400))]
                }, ct);
            Assert.True(project.Success, project.Message);
            var timeId = await db.Set<ProjectTime>().Where(x => x.ProjectId == project.Data).Select(x => x.Id).SingleAsync();

            db.ChangeTracker.Clear();
            (await db.Set<User>().SingleAsync(x => x.Id == deactivated.UserId)).Active = false;
            db.Remove(await db.Set<User>().SingleAsync(x => x.Id == deleted.UserId));
            await db.SaveChangesAsync();

            async Task<Dictionary<long, (long Id, decimal Fee)>> Rows()
            {
                db.ChangeTracker.Clear();
                return (await db.Set<ProjectStaff>().AsNoTracking().Where(x => x.ProjectTimeId == timeId).ToListAsync())
                    .ToDictionary(x => x.StaffUserRoleId, x => (x.Id, x.Fee.Amount));
            }
            async Task Save(ProjectTimeModel time)
            {
                db.ChangeTracker.Clear();
                var saved = await new UpdateProjectCommandHandler(uow, new Toman(), user, new NoEvents(), access, notifications)
                    .Handle(new UpdateProjectCommand
                    {
                        Id = project.Data, ProjectCode = "T-1", ProjectTypeIds = [typeId], FamilyId = family.Id, Description = "",
                        ProjectTimes = [time]
                    }, ct);
                Assert.True(saved.Success, saved.Message);
            }

            // The project still opens although one of its people was deleted.
            var get = await new GetProjectQueryHandler(uow, new SettingRepo(uow, null!), user).Handle(new(project.Data), ct);
            Assert.True(get.Success, get.Message);

            // A page cached before RemovedTeamIds sends only what it could draw, and here the user removed the active person.
            var before = await Rows();
            await Save(Time(timeId, null));
            var afterOld = await Rows();
            Assert.DoesNotContain(active.Id, afterOld.Keys);
            Assert.Equal((200m, 300m, 400m), (afterOld[deactivated.Id].Fee, afterOld[deleted.Id].Fee, afterOld[hidden.Id].Fee));
            Assert.Equal(before[deactivated.Id].Id, afterOld[deactivated.Id].Id);

            // The new page changes one fee, removes the deactivated person on purpose and says nothing about the others.
            await Save(Time(timeId, [afterOld[deactivated.Id].Id], Member(hidden, 450, afterOld[hidden.Id].Id), Member(active, 0)));
            var afterNew = await Rows();
            Assert.DoesNotContain(deactivated.Id, afterNew.Keys);
            Assert.Equal((300m, 450m, 0m), (afterNew[deleted.Id].Fee, afterNew[hidden.Id].Fee, afterNew[active.Id].Fee));
        }
        finally
        {
            await outer.RollbackAsync();
        }
    }
}
