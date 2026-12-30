using Studio.Application.Common;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Domain.Entities;
using Studio.Domain.Entities.Projects;
using Studio.Domain.Enums;
using Studio.UnitTests.Schedules;

namespace Studio.UnitTests.Projects;

/// <summary>The customer SMS of a preparation step: when it waits, when it is cancelled, when it is sent again.</summary>
public class StepSmsTests
{
    private const long First = 1, Retouch = 2, Approval = 3, Film = 12;
    private readonly IStudioUnitOfWork _uow = ScheduleNotificationDoubles.Create().Uow;
    private readonly Project _project = new() { Id = 5, TenantId = 1, FamilyId = 7 };

    public StepSmsTests()
    {
        AddStep(First, 1, Categories.DesignerSteps, "انتخاب طراح");
        AddStep(Retouch, 2, Categories.DesignerSteps, "روتوش");
        AddStep(Approval, 3, Categories.DesignerSteps, "تأیید مشتری");
        AddStep(11, 1, Categories.EditorSteps, "انتخاب تدوینگر");
        AddStep(Film, 2, Categories.EditorSteps, "تدوین");
        _uow.Projects.Add(_project);
        _uow.Families.Add(new Family
        {
            Id = 7, TenantId = 1, Title = "رضایی", FatherId = 70, MotherId = 71,
            Father = new Person { Id = 70, FirstName = "علی", LastName = "رضایی", Mobile = "09120000001" },
            Mother = new Person { Id = 71, FirstName = "سارا", LastName = "احمدی", Mobile = "09120000002" }
        });
    }

    [Fact]
    public async Task Entering_a_step_queues_its_sms_ten_minutes_later()
    {
        await Move(Retouch);

        var row = Assert.Single(_uow.NotificationSchedules);
        Assert.Equal((nameof(Project), 5L, (long?)Retouch, (long?)(100 + Retouch)), (row.EntityName, row.EntityId, row.StepId, row.TemplateId));
        Assert.InRange(row.SendAt, DateTime.Now.AddMinutes(9), DateTime.Now.AddMinutes(11));
    }

    [Fact]
    public async Task The_first_step_a_silent_step_and_a_move_back_queue_nothing()
    {
        await Move(First);
        Template(Retouch).Active = false;
        await Move(Retouch);
        await Move(Approval);
        Sent();
        Template(Retouch).Active = true;
        await Move(Retouch, forward: false);

        Assert.Equal(Approval, Assert.Single(_uow.NotificationSchedules).StepId);
    }

    [Fact]
    public async Task Leaving_the_step_in_time_cancels_the_waiting_sms_and_the_next_entry_queues_it_again()
    {
        await Move(Retouch);
        await Move(First, forward: false);
        Assert.True(Assert.Single(_uow.NotificationSchedules).Canceled);

        await Move(Retouch); // the customer never got it, so this is not a repeat

        Assert.Single(_uow.NotificationSchedules, x => !x.Canceled);
    }

    [Fact]
    public async Task Moving_on_quickly_leaves_only_the_sms_of_the_last_step()
    {
        await Move(Retouch);
        await Move(Approval);

        Assert.Equal(Approval, Assert.Single(_uow.NotificationSchedules, x => !x.Canceled).StepId);
    }

    [Theory]
    [InlineData(false, 0)]
    [InlineData(true, 1)]
    public async Task Coming_back_after_it_was_sent_sends_again_only_with_the_tick(bool repeat, int waiting)
    {
        Template(Approval).RepeatOnReentry = repeat;
        await Move(Approval);
        Sent();
        await Move(Retouch, forward: false);
        await Move(Approval);

        Assert.Equal(waiting, _uow.NotificationSchedules.Count(x => x.SentAt == null && !x.Canceled));
    }

    [Fact]
    public async Task A_second_move_while_one_waits_makes_no_second_sms()
    {
        await Move(Retouch);
        await Move(Retouch);

        Assert.Single(_uow.NotificationSchedules);
    }

    [Fact]
    public async Task The_boards_do_not_touch_each_other()
    {
        await Move(Retouch);
        await Move(Film, CheckListCategories.ProjectEditorStep);
        await Stager.MovedAsync(_project, CheckListCategories.ProjectEditorStep, null, forward: false, default);

        Assert.Equal(Retouch, Assert.Single(_uow.NotificationSchedules, x => !x.Canceled).StepId);
    }

    [Fact]
    public async Task Delivery_fills_the_text_and_reaches_both_parents()
    {
        await Move(Approval);

        var (plan, reason) = await StepSmsDelivery.ResolveAsync(_uow, Row(), default);

        Assert.Null(reason);
        Assert.Equal("رضایی عزیز، پروژه وارد مرحله تأیید مشتری شد", plan.Text);
        Assert.Equal([70L, 71L], plan.Persons.Select(x => x.Person.Id));
    }

    [Fact]
    public async Task Delivery_is_refused_when_things_changed_meanwhile()
    {
        await Move(Approval);
        async Task<string> Reason() => (await StepSmsDelivery.ResolveAsync(_uow, Row(), default)).CancelReason;

        Template(Approval).Active = false;
        Assert.Contains("خاموش", await Reason());
        Template(Approval).Active = true;
        _project.DesignerStepId = Retouch;
        Assert.Contains("دیگر در این مرحله نیست", await Reason());
        _project.DesignerStepId = Approval;
        _project.Deleted = true;
        Assert.Contains("حذف", await Reason());
        _project.Deleted = false;
        var family = _uow.Families.Single();
        family.Father.Mobile = family.Mother.Mobile = "";
        Assert.Contains("شماره موبایل", await Reason());
    }

    [Fact]
    public async Task A_step_that_shares_its_template_gets_its_own_on_save()
    {
        var shared = Template(Retouch);
        _uow.Items.Single(x => x.Id == Approval).NotificationTemplateId = shared.Id;
        shared.Active = false;

        var saved = await new StepSmsSettingsHandler(_uow).Handle(new SaveStepSmsCommand
        { StepId = Approval, Active = true, RepeatOnReentry = true, Text = " آماده است ", SendToMother = true }, default);

        Assert.True(saved.Success, saved.Message);
        var own = Template(Approval);
        Assert.NotEqual(shared.Id, own.Id);
        Assert.Equal((true, true, "آماده است", false, true), (own.Active, own.RepeatOnReentry, own.TemplateText, own.SendToFather, own.SendToMother));
        Assert.False(shared.Active);
    }

    [Fact]
    public async Task The_first_step_and_other_items_have_no_settings()
    {
        _uow.Items.Add(new Item { Id = 50, TenantId = 1, CategoryId = (short)Categories.Hall, Active = true, Title = "سالن" });
        var handler = new StepSmsSettingsHandler(_uow);

        Assert.Equal(ErrorType.Validation, (await handler.Handle(new GetStepSmsQuery(First), default)).ErrorType);
        Assert.Equal(ErrorType.Validation, (await handler.Handle(new SaveStepSmsCommand { StepId = First, Text = "x", SendToFather = true }, default)).ErrorType);
        Assert.Equal(ErrorType.NotFound, (await handler.Handle(new GetStepSmsQuery(50), default)).ErrorType);
        Assert.Equal("روتوش", (await handler.Handle(new GetStepSmsQuery(Retouch), default)).Data.StepTitle);
    }

    [Fact]
    public void Settings_need_a_text_and_a_recipient()
    {
        var validator = new SaveStepSmsCommandValidator();
        Assert.True(validator.Validate(new SaveStepSmsCommand { Text = "سلام", SendToFather = true }).IsValid);
        Assert.False(validator.Validate(new SaveStepSmsCommand { Text = " ", SendToFather = true }).IsValid);
        Assert.False(validator.Validate(new SaveStepSmsCommand { Text = "سلام" }).IsValid);
    }

    private StepSmsStager Stager => new(_uow);
    private NotificationSchedule Row() => _uow.NotificationSchedules.Single(x => !x.Canceled);
    private void Sent() => Row().SentAt = DateTime.Now;

    private async Task Move(long step, CheckListCategories board = CheckListCategories.ProjectDesignerStep, bool forward = true)
    {
        await Stager.MovedAsync(_project, board, step, forward, default);
        if (board == CheckListCategories.ProjectDesignerStep)
            _project.DesignerStepId = step;
        await _uow.SaveChangesAsync(default);
    }

    private NotificationTemplate Template(long step)
    {
        var id = _uow.Items.Single(x => x.Id == step).NotificationTemplateId;
        return _uow.NotificationTemplates.Single(x => x.Id == id);
    }

    private void AddStep(long id, short priority, Categories category, string title)
    {
        _uow.Items.Add(new Item { Id = id, TenantId = 1, CategoryId = (short)category, Active = true, Priority = priority, Title = title, NotificationTemplateId = 100 + id });
        _uow.NotificationTemplates.Add(new NotificationTemplate
        {
            Id = 100 + id, TenantId = 1, Active = true, SendToFather = true, SendToMother = true,
            Key = StepSmsRules.TemplateKey(StepSmsRules.WorkOf((short)category)!.Value),
            TemplateText = "{{عنوان خانواده}} عزیز، پروژه وارد مرحله {{مرحله جاری}} شد"
        });
    }
}
