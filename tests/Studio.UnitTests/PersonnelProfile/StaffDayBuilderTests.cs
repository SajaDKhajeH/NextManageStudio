using Studio.Application.Features.StaffDay;
using Studio.Domain.Enums;

namespace Studio.UnitTests.PersonnelProfile;

public class StaffDayBuilderTests
{
    private static readonly StaffDayScope Scope = new(new DateTime(2027, 1, 1));
    private static readonly DateTime Now = new(2027, 1, 1, 18, 10, 0);

    private static DateTime At(int hour, int minute, int second = 0) => Scope.FromUtc.AddHours(hour).AddMinutes(minute).AddSeconds(second);

    private static StaffPerson Person(long id, string name, Roles role) => new(id, name, true, [new((byte)role, role.ToString())]);

    private static StaffDayDto Build(IReadOnlyList<StaffPerson> people, IReadOnlyList<StaffAct> acts, Dictionary<long, StaffPresence>? presence = null, StaffDayScope? scope = null)
        => StaffDayBuilder.Build(new StaffDayFacts(people, presence ?? [], acts, null), scope ?? Scope, Now, "تومان");

    [Fact]
    public void Sign_in_open_session_and_absence_are_told_apart()
    {
        var people = new[] { Person(1, "مدیر", Roles.Admin), Person(2, "منشی", Roles.Secretary), Person(3, "تدوین", Roles.Editor), Person(4, "طراح", Roles.Designer), Person(5, "کرین", Roles.Crane) };
        var day = Build(people, [], new()
        {
            [1] = new(At(9, 0), null, false, At(9, 0)), [2] = new(At(9, 4), null, false, At(9, 4)),
            [3] = new(null, At(-20, 0), true, At(-20, 0)), [4] = new(null, null, false, At(-14, -45))
        });

        Assert.Equal(["تدوین", "منشی", "مدیر"], day.People.Select(x => x.Name)); // the manager last
        Assert.Equal("09:04", day.People[1].SignIn);
        Assert.Equal((null, "1405/10/10"), (day.People[0].SignIn, day.People[0].OpenSince));
        // Who cannot sign in is not missing.
        Assert.Equal("طراح", Assert.Single(day.Absent).Name);
        Assert.Equal("1405/10/10 09:15", day.Absent[0].LastSignIn);
        Assert.Equal((3, 4), (day.Totals.SignedIn, day.Totals.Staff));
        Assert.Equal(("18:10", null, "جمعه 11 دی 1405"), (day.Now, day.Next, day.Title));
        Assert.Equal(5, day.Roles.Count);
    }

    [Fact]
    public void A_role_filters_people_and_totals()
    {
        var facts = new StaffDayFacts([Person(2, "منشی", Roles.Secretary), Person(3, "طراح", Roles.Designer)], new Dictionary<long, StaffPresence>(),
            [new(2, At(9, 0), StaffActKind.Edit), new(3, At(9, 0), StaffActKind.Edit)], null);
        var day = StaffDayBuilder.Build(facts, Scope, Now, "تومان", (int)Roles.Designer);
        Assert.Equal(("طراح", 1, 1, 2), (Assert.Single(day.People).Name, day.Totals.Edits, day.Totals.Staff, day.Roles.Count));
    }

    [Fact]
    public void A_session_that_outlived_the_day_counts_only_with_work()
    {
        var presence = new Dictionary<long, StaffPresence> { [2] = new(null, At(-20, 0), false, At(-20, 0)) };
        var people = new[] { Person(2, "منشی", Roles.Secretary) };
        Assert.Single(Build(people, [], presence).Absent);
        Assert.Equal("1405/10/10", Assert.Single(Build(people, [new(2, At(10, 0), StaffActKind.Followup)], presence).People).OpenSince);
    }

    [Fact]
    public void Two_saves_of_one_press_are_one_edit()
    {
        StaffAct Edit(DateTime at, params StaffChange[] changes) => new(2, at, StaffActKind.Edit) { Subject = StaffEditSubject.Invoice, SubjectId = 7, Name = "1042", Changes = changes };
        var day = Build([Person(2, "منشی", Roles.Secretary)],
        [
            Edit(At(10, 0), new("مبلغ نهایی", null, null, 100, 0), new("تاریخ", "1405/10/01", "1405/10/02")),
            Edit(At(10, 0, 1), new StaffChange("مبلغ نهایی", null, null, 0, 900)),
            Edit(At(12, 0), new StaffChange("تخفیف", null, null, 0, 500_000))
        ]);

        var items = Assert.Single(day.People).Items;
        Assert.Equal(2, items.Count);
        Assert.Equal("فاکتور 1042 را ویرایش کرد", items[0].Title);
        Assert.Equal(new StaffDayChangeDto("تخفیف", "0 تومان", "500,000 تومان"), Assert.Single(items[0].Changes));
        Assert.Equal([new StaffDayChangeDto("مبلغ نهایی", "100 تومان", "900 تومان"), new StaffDayChangeDto("تاریخ", "1405/10/01", "1405/10/02")], items[1].Changes);
        Assert.Equal(2, day.Totals.Edits);
    }

    [Fact]
    public void A_return_replaces_its_move_and_a_new_project_hides_its_first_steps()
    {
        StaffAct Move(StaffActKind kind, long project, DateTime at, long? from) => new(3, at, kind) { ProjectId = project, Board = ProductionTransitionKind.PhotoStage, FromId = from, From = from is null ? null : "رتوش", To = "انتخاب" };
        var day = Build([Person(3, "طراح", Roles.Designer)],
        [
            Move(StaffActKind.Step, 1, At(10, 0), 5), Move(StaffActKind.Return, 1, At(10, 0, 1), 5) with { Name = "اصلاح", Text = "علت: رنگ" },
            new(3, At(11, 0), StaffActKind.Project) { ProjectId = 2 }, Move(StaffActKind.Step, 2, At(11, 0), null),
            Move(StaffActKind.Step, 1, At(12, 0), 5)
        ]);

        Assert.Equal(["کار عکس را به مرحله بعد برد", "پروژه جدید ساخت", "کار عکس را برای اصلاح برگرداند"], day.People[0].Items.Select(x => x.Title));
        Assert.Equal("از «رتوش» به «انتخاب»، علت: رنگ", day.People[0].Items[2].Detail);
    }

    [Fact]
    public void One_finished_work_is_counted_once_and_the_programme_is_not_work()
    {
        StaffAct Done(DateTime at) => new(3, at, StaffActKind.Done) { ProjectId = 1, Board = ProductionTransitionKind.PhotoStage };
        var day = Build([Person(3, "طراح", Roles.Designer), Person(4, "عکاس", Roles.Photographer)],
            [Done(At(10, 0)), Done(At(10, 30)), new(4, At(12, 0), StaffActKind.Session), new(4, At(10, 0), StaffActKind.Session), new(99, At(9, 0), StaffActKind.Cost)]);

        Assert.Equal(1, day.Totals.Done);
        Assert.Equal(new StaffDayCountDto("done", "کار تمام‌شده", 1), Assert.Single(day.People[0].Counts));
        var photographer = day.People[1];
        Assert.Null(photographer.LastAt);
        Assert.Equal(["10:00", "12:00"], photographer.Items.Select(x => x.Time));
        Assert.Equal("عکاس", Assert.Single(day.Absent).Name); // on the programme, but not signed in
        Assert.Equal(2, day.People.Count); // work of an unknown id (the system) is nobody's
    }

    [Fact]
    public void A_deletion_says_what_was_deleted()
    {
        var day = Build([Person(2, "منشی", Roles.Secretary)],
            [new(2, At(11, 20), StaffActKind.Delete) { Subject = StaffEditSubject.Cost, Name = "لوازم دکور", Changes = [new("مبلغ", null, null, 800_000)] }]);
        var item = Assert.Single(day.People[0].Items);
        Assert.Equal(("هزینه لوازم دکور را حذف کرد", "مبلغ: 800,000 تومان", "delete", 0), (item.Title, item.Detail, item.Kind, item.Changes.Count));
    }
}
