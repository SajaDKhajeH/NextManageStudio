using System.Globalization;
using Studio.Application.Common;
using Studio.Application.Features.Projects.Notifications;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Projects;

public class ProjectNotificationsTests
{
    private const long ReminderTemplateId = 1, AssignedTemplateId = 2;

    [Fact]
    public async Task New_project_queues_one_reminder_per_upcoming_staffed_time_and_one_assignment_message()
    {
        var uow = Seed();
        var project = Project(Time(11, 10, staff: 7), Time(12, -3, staff: 7), Time(13, 20, staff: null));

        await Stage(uow, project, null);

        var reminder = Assert.Single(Rows(uow, nameof(ProjectTime)));
        Assert.Equal(11, reminder.EntityId);
        Assert.Equal(Shamsi(10).ToMiladiDate().AddDays(-2), reminder.SendAt);
        Assert.NotNull(reminder.OperationId); // distinguishes staged rows from held legacy ProjectTime rows
        var assigned = Assert.Single(Rows(uow, nameof(Project)));
        Assert.Equal(AssignedTemplateId, assigned.TemplateId);
        Assert.Equal(5, assigned.EntityId);
    }

    [Fact]
    public async Task Saving_an_unchanged_project_queues_nothing_new_and_cancels_nothing()
    {
        var uow = Seed();
        var project = Project(Time(11, 10, staff: 7));
        await Stage(uow, project, null);
        var before = ProjectTeamSnapshot.Capture(project);

        await Stage(uow, project, before);

        Assert.Equal(2, uow.NotificationSchedules.Count());
        Assert.DoesNotContain(uow.NotificationSchedules, x => x.Canceled);
    }

    [Fact]
    public async Task Moving_a_time_replaces_its_reminder_and_removing_a_time_cancels_it()
    {
        var uow = Seed();
        var project = Project(Time(11, 10, staff: 7), Time(12, 15, staff: 7));
        await Stage(uow, project, null);
        var before = ProjectTeamSnapshot.Capture(project);

        project.ProjectTimes.Single(x => x.Id == 11).Date = Shamsi(30);
        project.ProjectTimes.Remove(project.ProjectTimes.Single(x => x.Id == 12));
        await Stage(uow, project, before);

        var live = Rows(uow, nameof(ProjectTime)).Where(x => !x.Canceled).ToList();
        var moved = Assert.Single(live);
        Assert.Equal(11, moved.EntityId);
        Assert.Equal(Shamsi(30).ToMiladiDate().AddDays(-2), moved.SendAt);
        Assert.Equal(2, Rows(uow, nameof(ProjectTime)).Count(x => x.Canceled));
    }

    [Fact]
    public async Task A_delivered_reminder_is_not_queued_again_for_the_same_date()
    {
        var uow = Seed();
        var project = Project(Time(11, 10, staff: 7));
        await Stage(uow, project, null);
        Rows(uow, nameof(ProjectTime)).Single().SentAt = DateTime.Now;

        await Stage(uow, project, ProjectTeamSnapshot.Capture(project));

        Assert.Single(Rows(uow, nameof(ProjectTime)));
    }

    [Fact]
    public async Task Assignment_message_is_requeued_only_when_the_staff_roster_changes()
    {
        var uow = Seed();
        var project = Project(Time(11, 10, staff: 7));
        await Stage(uow, project, null);

        // Same roster: nothing new.
        await Stage(uow, project, ProjectTeamSnapshot.Capture(project));
        Assert.Single(Rows(uow, nameof(Project)));

        // New staff member: the pending message is replaced.
        var before = ProjectTeamSnapshot.Capture(project);
        project.ProjectTimes.Single().Staffs.Add(new ProjectStaff { Id = 31, StaffUserRoleId = 8 });
        await Stage(uow, project, before);
        var rows = Rows(uow, nameof(Project)).ToList();
        Assert.Equal(2, rows.Count);
        Assert.Single(rows, x => x.Canceled);
    }

    [Fact]
    public async Task Inactive_staff_section_or_disabled_template_queues_nothing()
    {
        var uow = Seed(reminderActive: false);
        var project = Project(Time(11, 10, staff: 7));
        await Stage(uow, project, null);
        Assert.Empty(Rows(uow, nameof(ProjectTime)));

        var uow2 = Seed();
        var inactive = Project(Time(11, 10, staff: 7));
        inactive.ProjectTimes.Single().StaffsActive = false;
        await Stage(uow2, inactive, null);
        Assert.Empty(uow2.NotificationSchedules);
    }

    [Fact]
    public async Task Legacy_project_time_rows_without_operation_id_are_left_untouched()
    {
        var uow = Seed();
        var legacy = new NotificationSchedule(nameof(ProjectTime), 11, DateTime.Now, ReminderTemplateId) { Id = 900, TenantId = 1 };
        uow.NotificationSchedules.Add(legacy);
        var project = Project(Time(11, 10, staff: 7));

        await Stage(uow, project, null);

        Assert.False(legacy.Canceled);
        Assert.Null(legacy.SentAt);
    }

    private static async Task Stage(IStudioUnitOfWork uow, Project project, ProjectTeamSnapshot before)
    {
        await new ProjectNotifications(uow).StageAsync(project, before, default);
        await uow.SaveChangesAsync(default);
    }

    private static IEnumerable<NotificationSchedule> Rows(IStudioUnitOfWork uow, string entityName)
        => uow.NotificationSchedules.Where(x => x.EntityName == entityName).ToList();

    private static IStudioUnitOfWork Seed(bool reminderActive = true)
    {
        var (uow, _) = ScheduleNotificationDoubles.Create();
        uow.NotificationTemplates.Add(new NotificationTemplate
        {
            Id = ReminderTemplateId, TenantId = 1, Key = NotificationTemplateKeys.ProjectBeneficiaryReminder,
            Active = reminderActive, SendSms = true, SendDaysToEvent = 2
        });
        uow.NotificationTemplates.Add(new NotificationTemplate
        {
            Id = AssignedTemplateId, TenantId = 1, Key = NotificationTemplateKeys.ProjectBeneficiaryCreateProject,
            Active = true, SendSms = true, SendHoursToEvent = 0
        });
        return uow;
    }

    private static Project Project(params ProjectTime[] times)
        => new() { Id = 5, TenantId = 1, ProjectTimes = times.ToList() };

    private static ProjectTime Time(long id, int daysFromNow, long? staff) => new()
    {
        Id = id,
        TenantId = 1,
        ProjectId = 5,
        Date = Shamsi(daysFromNow),
        StaffsActive = true,
        Staffs = staff == null ? [] : [new ProjectStaff { Id = id * 10, StaffUserRoleId = staff.Value }]
    };

    private static string Shamsi(int daysFromNow)
    {
        var d = DateTime.Now.Date.AddDays(daysFromNow);
        var pc = new PersianCalendar();
        return $"{pc.GetYear(d):0000}/{pc.GetMonth(d):00}/{pc.GetDayOfMonth(d):00}";
    }
}

internal static class ShamsiTestExtensions
{
    public static DateTime ToMiladiDate(this string shamsi) => Studio.Shared.Extentions.DateTimeExtentions.ToMiladi(shamsi).Date;
}
