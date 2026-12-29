using Studio.Application.Features.StaffPay.Engine;
using Studio.Domain.Enums;

namespace Studio.UnitTests.StaffPay;

public class PayCalculatorTests
{
    private const byte Photographer = (byte)Roles.Photographer, Designer = (byte)Roles.Designer, Editor = (byte)Roles.Editor,
        Reservation = (byte)Roles.Reservation, Selection = (byte)Roles.PhotoSelection;
    private const long Sara = 1, Maryam = 2, Reza = 3;
    private const long Bride = 10, Baby = 11;
    private const string Start = "1405/10/01", Today = "1405/11/15";

    private static PayWork Time(long id, byte role, long? user, string day, long project = 1) => new()
    {
        Source = PaySource.TeamRow, SourceId = id, TeamRowId = id, Work = role == Reservation ? StaffPayWork.Appointment : StaffPayWork.Time,
        RoleId = role, UserId = user, ProjectId = project, Day = day, RateDay = day, TypeIds = [Bride]
    };

    private static PayWork Photo(long id, long? user, string day, int? photos, long project = 1) => new()
    {
        Source = PaySource.Photo, SourceId = id, Work = StaffPayWork.Photo, RoleId = Designer, UserId = user, ProjectId = project,
        Day = day, RateDay = day, TypeIds = [Bride], Photos = photos
    };

    private static PayWork Video(long id, long user, string day, int? minutes, long? clip = null) => new()
    {
        Source = PaySource.Video, SourceId = id, Work = StaffPayWork.Video, RoleId = Editor, UserId = user, ProjectId = 1,
        Day = day, RateDay = day, TypeIds = [Bride], Minutes = minutes, ClipTypeId = clip
    };

    private static PayWork Appointment(long id, long? user, string day, long? project = null, string registered = Start) => new()
    {
        Source = PaySource.Appointment, SourceId = id, ScheduleId = id, Work = StaffPayWork.Appointment, RoleId = Reservation, UserId = user,
        ProjectId = project, Day = day, RateDay = registered, RegisteredOn = registered, TypeIds = [Bride]
    };

    private static PayRule Unit(byte role, StaffPayWork work, decimal rate, StaffPayUnit unit = StaffPayUnit.Job, string from = Start) => new()
    { RoleId = role, Work = work, Method = StaffPayMethod.PerUnit, Unit = unit, Rate = rate, EffectiveFrom = from };

    private static PayRule Percent(byte role, StaffPayWork work, decimal rate) => new()
    { RoleId = role, Work = work, Method = StaffPayMethod.Percent, Rate = rate, EffectiveFrom = Start };

    // Statuses: 1 new, 2 delivered, 3 finished, 4 failed. Photo steps: 21 design, 22 waiting for the customer, 23 done.
    private static PayProject Project(long id = 1, params PayMove[] moves) => new() { Id = id, StatusId = 1, Moves = moves };
    private static PayProject Designed(string on, long id = 1)
        => Project(id, new PayMove(PayMoveKind.Photo, 21, Start), new PayMove(PayMoveKind.Photo, 23, on)) with { PhotoStepId = 23 };

    private static PayWorld World(IReadOnlyList<PayWork> works, IReadOnlyList<PayRule> rules, params PayProject[] projects) => new()
    {
        Today = Today, StartDate = Start, PhotoDoneStepId = 23, VideoDoneStepId = 33,
        StepPriority = new Dictionary<long, int> { [21] = 1, [22] = 2, [23] = 3, [33] = 3 },
        StatusPriority = new Dictionary<long, int> { [1] = 1, [2] = 2, [3] = 3, [4] = 4 },
        Works = works, Rules = rules,
        Projects = (projects.Length == 0 ? [Project()] : projects).ToDictionary(x => x.Id)
    };

    private static PayInvoice Invoice(decimal sum, decimal discount, decimal tax, params PayReceipt[] receipts) => new()
    { Id = 5, ProjectId = 1, Day = "1405/10/02", Sum = sum, Discount = discount, Tax = tax, Receipts = receipts };

    [Fact]
    public void A_time_is_paid_once_its_day_has_passed()
    {
        var result = PayCalculator.Calculate(World(
            [Time(1, Photographer, Sara, "1405/10/05"), Time(2, Photographer, Sara, Today), Time(3, Photographer, Sara, "1405/09/30")],
            [Unit(Photographer, StaffPayWork.Time, 1_500_000)]));

        var line = Assert.Single(result.Lines);
        Assert.Equal((1L, 1_500_000m, "1405/10/05"), (line.Work.SourceId, line.Amount, line.EarnedOn));
        var pending = Assert.Single(result.Pending); // today is not over yet
        Assert.Equal((2L, 1_500_000m), (pending.Work.SourceId, pending.Estimate));
        Assert.Empty(result.Issues); // the work before the start date is ignored
    }

    [Fact]
    public void A_typed_amount_replaces_the_rule_and_no_pay_is_a_visible_zero()
    {
        var result = PayCalculator.Calculate(World(
            [Time(1, Photographer, Sara, "1405/10/05") with { Typed = 900_000 }, Time(2, Photographer, Reza, "1405/10/05") with { NoPay = true }],
            [Unit(Photographer, StaffPayWork.Time, 1_500_000)]));

        Assert.Equal([(PayLineKind.Typed, 900_000m), (PayLineKind.NoPay, 0m)], result.Lines.Select(x => (x.Kind, x.Amount)));
    }

    [Fact]
    public void The_most_specific_rule_wins()
    {
        var general = Unit(Photographer, StaffPayWork.Time, 100);
        PayRule[] rules =
        [
            general, general with { ProjectTypeId = Bride, Rate = 200 }, general with { UserId = Sara, Rate = 300 },
            general with { UserId = Sara, ProjectTypeId = Bride, Rate = 400 }, general with { UserId = Reza, Method = StaffPayMethod.SameAsGeneral }
        ];
        decimal Rate(long user, params long[] types) => new PayRules(rules).Find(Photographer, StaffPayWork.Time, user, types, Today).Rate;

        Assert.Equal(400, Rate(Sara, Bride));
        Assert.Equal(300, Rate(Sara, Baby));
        Assert.Equal(200, Rate(Maryam, Bride));
        Assert.Equal(100, Rate(Maryam, Baby));
        Assert.Equal(200, Rate(Reza, Bride)); // the exception ended
        Assert.Equal(200, Rate(Maryam, Baby, Bride)); // no rule for the leading type: the next one decides
    }

    [Fact]
    public void A_new_rate_does_not_change_earlier_work()
    {
        var result = PayCalculator.Calculate(World(
            [Time(1, Photographer, Sara, "1405/10/30"), Time(2, Photographer, Sara, "1405/11/01")],
            [Unit(Photographer, StaffPayWork.Time, 100), Unit(Photographer, StaffPayWork.Time, 150, from: "1405/11/01")]));
        Assert.Equal([100m, 150m], result.Lines.Select(x => x.Amount));
    }

    [Fact]
    public void Design_is_earned_in_the_month_it_was_finished()
    {
        var rule = Unit(Designer, StaffPayWork.Photo, 15_000, StaffPayUnit.SelectedPhoto);
        var done = PayCalculator.Calculate(World([Photo(1, Maryam, "1405/10/05", 200)], [rule], Designed("1405/11/03")));
        Assert.Equal(("1405/11/03", 3_000_000m, false), (done.Lines[0].EarnedOn, done.Lines[0].Amount, done.Lines[0].DayUnknown));

        var unfinished = PayCalculator.Calculate(World([Photo(1, Maryam, "1405/10/05", 60)], [rule],
            Project(1, new PayMove(PayMoveKind.Photo, 21, Start)) with { PhotoStepId = 21 }));
        Assert.Empty(unfinished.Lines);
        Assert.Equal((PayPendingReason.StepNotReached, 900_000m), (unfinished.Pending[0].Reason, unfinished.Pending[0].Estimate));

        // Sent back and finished again: the last time counts. Finished before the history was kept: still paid, and said so.
        var again = PayCalculator.Calculate(World([Photo(1, Maryam, "1405/10/05", 10)], [rule], Project(1,
            new PayMove(PayMoveKind.Photo, 23, "1405/10/20"), new PayMove(PayMoveKind.Photo, 22, "1405/10/21"),
            new PayMove(PayMoveKind.Photo, 23, "1405/11/02")) with { PhotoStepId = 23 }));
        Assert.Equal("1405/11/02", again.Lines[0].EarnedOn);
        var unknown = PayCalculator.Calculate(World([Photo(1, Maryam, "1405/10/05", 10)], [rule], Project() with { PhotoStepId = 23 }));
        Assert.Equal(("1405/10/05", true), (unknown.Lines[0].EarnedOn, unknown.Lines[0].DayUnknown));
    }

    [Fact]
    public void A_time_marked_done_is_earned_that_day_whatever_the_project_waits_for()
    {
        var rule = Unit(Designer, StaffPayWork.Photo, 100, StaffPayUnit.SelectedPhoto);
        var open = Project(1, new PayMove(PayMoveKind.Photo, 21, Start)) with { PhotoStepId = 21 };
        var result = PayCalculator.Calculate(World([Photo(1, Maryam, "1405/10/05", 10) with { DoneOn = "1405/10/20" }, Photo(2, Maryam, "1405/11/01", 10)], [rule], open));
        Assert.Equal((1L, "1405/10/20", 1000m), (Assert.Single(result.Lines).Work.SourceId, result.Lines[0].EarnedOn, result.Lines[0].Amount));
        Assert.Equal((2L, PayPendingReason.StepNotReached), (Assert.Single(result.Pending).Work.SourceId, result.Pending[0].Reason));

        // Its own day stands, also when the card reaches the last step later or the project fails.
        var works = new[] { Photo(1, Maryam, "1405/10/05", 10) with { DoneOn = "1405/10/20" } };
        Assert.Equal("1405/10/20", Assert.Single(PayCalculator.Calculate(World(works, [rule], Designed("1405/11/03"))).Lines).EarnedOn);
        var failed = Project(1, new PayMove(PayMoveKind.Status, 4, "1405/10/25")) with { StatusId = 4, Failed = true, PhotoStepId = 21 };
        var kept = PayCalculator.Calculate(World(works, [rule], failed));
        Assert.Equal(1000, Assert.Single(kept.Lines).Amount);
        Assert.Empty(kept.Issues);
    }

    [Fact]
    public void One_designer_moving_the_card_does_not_finish_the_work_of_another()
    {
        var rule = Unit(Designer, StaffPayWork.Photo, 100, StaffPayUnit.SelectedPhoto);
        PayWork[] works = [Photo(1, Maryam, "1405/10/05", 10), Photo(2, Reza, "1405/10/06", 10)];
        PayProject Moved(params PayMove[] moves) => Project(1, moves) with { PhotoStepId = 23 };

        var byMaryam = PayCalculator.Calculate(World(works, [rule], Moved(new PayMove(PayMoveKind.Photo, 23, "1405/10/20", Maryam))));
        Assert.Equal(Maryam, Assert.Single(byMaryam.Lines).UserId);
        Assert.Equal((Reza, PayPendingReason.StepNotReached), (Assert.Single(byMaryam.Pending).UserId, byMaryam.Pending[0].Reason));

        // The office's move speaks for everybody; so does one of somebody who is no longer named on the project.
        Assert.Equal(2, PayCalculator.Calculate(World(works, [rule], Moved(new PayMove(PayMoveKind.Photo, 23, "1405/10/20")))).Lines.Count);
        Assert.Equal(2, PayCalculator.Calculate(World(works, [rule], Moved(new PayMove(PayMoveKind.Photo, 23, "1405/10/20", 99)))).Lines.Count);
        var confirmed = PayCalculator.Calculate(World(works, [rule],
            Moved(new PayMove(PayMoveKind.Photo, 23, "1405/10/20", Maryam), new PayMove(PayMoveKind.Photo, 23, "1405/10/28"))));
        Assert.Equal(["1405/10/20", "1405/10/28"], confirmed.Lines.Select(x => x.EarnedOn));

        // A finished project leaves nobody behind.
        var finished = Moved(new PayMove(PayMoveKind.Photo, 23, "1405/10/20", Maryam), new PayMove(PayMoveKind.Status, 3, "1405/11/02")) with { StatusId = 3, Finished = true };
        Assert.Equal(["1405/10/20", "1405/11/02"], PayCalculator.Calculate(World(works, [rule], finished)).Lines.Select(x => x.EarnedOn));
    }

    [Fact]
    public void A_finished_project_ends_its_design_work_even_if_the_steps_were_never_moved()
    {
        var project = Project(1, new PayMove(PayMoveKind.Status, 3, "1405/11/01")) with { StatusId = 3, Finished = true };
        var result = PayCalculator.Calculate(World([Photo(1, Maryam, "1405/10/05", 10)],
            [Unit(Designer, StaffPayWork.Photo, 100, StaffPayUnit.SelectedPhoto)], project));
        Assert.Equal(("1405/11/01", 1000m), (result.Lines[0].EarnedOn, result.Lines[0].Amount));
    }

    [Fact]
    public void Due_work_that_cannot_be_calculated_is_an_issue_never_zero()
    {
        var works = new[]
        {
            Photo(1, Maryam, "1405/10/05", null), Photo(2, null, "1405/10/05", 10), Time(3, Photographer, Sara, "1405/10/05"),
            Video(4, Reza, "1405/10/05", 0)
        };
        var result = PayCalculator.Calculate(World(works,
            [Unit(Designer, StaffPayWork.Photo, 100, StaffPayUnit.SelectedPhoto), Unit(Editor, StaffPayWork.Video, 100, StaffPayUnit.Minute)],
            Designed("1405/10/10") with { VideoStepId = 33 }));
        Assert.Empty(result.Lines);
        Assert.Equal([PayIssueCode.NoPhotoCount, PayIssueCode.NoPerson, PayIssueCode.NoRule, PayIssueCode.NoFilmLength],
            result.Issues.OrderBy(x => x.Work.SourceId).Select(x => x.Code));
    }

    [Fact]
    public void A_role_without_commission_is_not_an_issue()
    {
        var result = PayCalculator.Calculate(World([Time(1, Photographer, Sara, "1405/10/05")],
            [Unit(Photographer, StaffPayWork.Time, 0) with { Method = StaffPayMethod.None }]));
        Assert.Empty(result.Lines);
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Films_take_the_fixed_amount_of_their_clip_type_or_the_minutes()
    {
        var rule = Unit(Editor, StaffPayWork.Video, 100_000, StaffPayUnit.Minute) with { ClipAmounts = new Dictionary<long, decimal> { [7] = 600_000 } };
        var result = PayCalculator.Calculate(World([Video(1, Reza, "1405/10/05", 25), Video(2, Reza, "1405/10/05", 0, clip: 7)], [rule],
            Project() with { VideoStepId = 33 }));
        Assert.Equal([2_500_000m, 600_000m], result.Lines.Select(x => x.Amount));
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void Tiers_apply_to_their_own_part_and_restart_each_month()
    {
        var rule = Unit(Designer, StaffPayWork.Photo, 15_000, StaffPayUnit.SelectedPhoto) with { Tiers = [new PayTier(500, 18_000)] };
        var result = PayCalculator.Calculate(World(
            [Photo(1, Maryam, "1405/10/02", 400, 1), Photo(2, Maryam, "1405/10/03", 220, 2), Photo(3, Maryam, "1405/10/04", 100, 3)], [rule],
            Designed("1405/10/10", 1), Designed("1405/10/12", 2), Designed("1405/11/01", 3)));

        Assert.Equal(9_660_000m, result.Lines.Where(x => x.EarnedOn.StartsWith("1405/10")).Sum(x => x.Amount));
        Assert.Equal([new PaySegment(100, 15_000, 1_500_000), new PaySegment(120, 18_000, 2_160_000)], result.Lines[1].Segments);
        Assert.Equal(1_500_000m, result.Lines[2].Amount);
    }

    [Fact]
    public void Percent_tiers_match_the_agreed_example()
    {
        var rule = Percent(Reservation, StaffPayWork.Appointment, 2) with { Tiers = [new(100_000_000, 3), new(200_000_000, 4)] };
        decimal For(decimal sales) => PayRules.Split(rule, 0, sales).Sum(x => x.Amount);
        Assert.Equal((5_000_000m, 5_040_000m, 7_000_000m), (For(200_000_000), For(201_000_000), For(250_000_000)));
        Assert.Equal(For(250_000_000), PayRules.Split(rule, 0, 150_000_000).Concat(PayRules.Split(rule, 150_000_000, 100_000_000)).Sum(x => x.Amount));
    }

    [Fact]
    public void Percent_follows_the_customers_money_without_tax()
    {
        // 40m of items, 4m discount, 3.6m tax: 3% of 36m, half of it paid.
        var world = World([Appointment(1, Sara, "1405/10/20", project: 1)], [Percent(Reservation, StaffPayWork.Appointment, 3)]) with
        { Invoices = [Invoice(40_000_000, 4_000_000, 3_600_000, new PayReceipt("1405/10/10", 19_800_000))] };
        var result = PayCalculator.Calculate(world);
        Assert.Equal((540_000m, "1405/10/10"), (Assert.Single(result.Lines).Amount, result.Lines[0].EarnedOn));
        Assert.Equal((PayPendingReason.CustomerOwes, 540_000m), (Assert.Single(result.Pending).Reason, result.Pending[0].Estimate));

        // Paid in two months, by two people, and more than the invoice: never more than the whole.
        world = world with
        {
            Works = [Time(1, Selection, Sara, "1405/10/05"), Time(2, Selection, Reza, "1405/10/05"), Time(3, Selection, Reza, "1405/10/06")],
            Rules = [Percent(Selection, StaffPayWork.Time, 3)],
            Invoices = [Invoice(40_000_000, 4_000_000, 3_600_000, new("1405/10/10", 19_800_000), new("1405/11/02", 30_000_000))]
        };
        result = PayCalculator.Calculate(world);
        Assert.Equal(1_080_000m, result.Lines.Sum(x => x.Amount));
        Assert.Equal([270_000m, 270_000m, 270_000m, 270_000m], result.Lines.Select(x => x.Amount));
        Assert.Empty(result.Pending);
    }

    [Theory]
    [InlineData(StaffPayPercentBase.AfterDiscount, 360_000)]
    [InlineData(StaffPayPercentBase.BeforeDiscount, 400_000)]
    [InlineData(StaffPayPercentBase.AfterDiscountWithTax, 396_000)]
    [InlineData(StaffPayPercentBase.BeforeDiscountWithTax, 436_000)]
    public void Percent_bases(StaffPayPercentBase from, decimal expected)
    {
        var result = PayCalculator.Calculate(World([Appointment(1, Sara, "1405/10/20", project: 1)],
            [Percent(Reservation, StaffPayWork.Appointment, 1) with { PercentBase = from }]) with
        { Invoices = [Invoice(40_000_000, 4_000_000, 3_600_000, new PayReceipt("1405/10/10", 39_600_000))] });
        Assert.Equal(expected, result.Lines[0].Amount);
    }

    [Fact]
    public void Thirds_that_add_up_do_not_lose_a_unit()
    {
        var result = PayCalculator.Calculate(World(
            [Time(1, Selection, Sara, "1405/10/05"), Time(2, Selection, Reza, "1405/10/05"), Time(3, Selection, Maryam, "1405/10/05")],
            [Percent(Selection, StaffPayWork.Time, 3)]) with { Invoices = [Invoice(1000, 0, 0, new PayReceipt("1405/10/10", 1000))] });
        Assert.All(result.Lines, x => Assert.Equal(10, x.Amount));
    }

    [Fact]
    public void A_booking_copied_to_the_projects_team_is_paid_once()
    {
        var rule = Unit(Reservation, StaffPayWork.Appointment, 50_000);
        var row = Time(9, Reservation, Sara, "1405/10/20") with { ScheduleId = 1 };
        var once = PayCalculator.Calculate(World([Appointment(1, Sara, "1405/10/20", project: 1), row], [rule]));
        Assert.Equal((PaySource.Appointment, 50_000m), (Assert.Single(once.Lines).Work.Source, once.Lines[0].Amount));

        var typed = PayCalculator.Calculate(World([Appointment(1, Sara, "1405/10/20", project: 1), row with { Typed = 70_000 }], [rule]));
        Assert.Equal(70_000m, Assert.Single(typed.Lines).Amount);

        // Nobody on the appointment, or a project made without one: the team row counts by itself.
        Assert.Single(PayCalculator.Calculate(World([Appointment(1, null, "1405/10/20", project: 1), row], [rule])).Lines);
        Assert.Single(PayCalculator.Calculate(World([row with { ScheduleId = null }], [rule])).Lines);

        var two = PayCalculator.Calculate(World([Appointment(1, Sara, "1405/10/20", project: 1), row with { UserId = Reza }], [rule]));
        Assert.Equal(Sara, Assert.Single(two.Lines).UserId);
        Assert.Equal(PayIssueCode.OtherReserver, Assert.Single(two.Issues).Code);
    }

    [Fact]
    public void Appointment_paid_on_deposit()
    {
        var rule = Unit(Reservation, StaffPayWork.Appointment, 50_000) with { EarnWhen = StaffPayEarnWhen.DepositPaid };
        var later = "1405/12/20";
        var result = PayCalculator.Calculate(World(
        [
            Appointment(1, Sara, later) with { DepositRequired = true, DepositOn = "1405/10/09" },
            Appointment(2, Sara, later) with { DepositRequired = true }, Appointment(3, Sara, later, registered: "1405/11/01")
        ], [rule]));
        Assert.Equal(["1405/10/09", "1405/11/01"], result.Lines.Select(x => x.EarnedOn));
        Assert.Equal(PayPendingReason.DepositNotPaid, Assert.Single(result.Pending).Reason);
    }

    [Fact]
    public void A_failed_project_keeps_finished_work_and_asks_about_the_rest()
    {
        var failed = Project(1, new PayMove(PayMoveKind.Status, 4, "1405/10/15")) with { StatusId = 4, Failed = true, PhotoStepId = 21 };
        PayWork[] works = [Time(1, Photographer, Sara, "1405/10/05"), Time(2, Photographer, Sara, "1405/10/25"), Photo(3, Maryam, "1405/10/05", 50)];
        PayRule[] rules = [Unit(Photographer, StaffPayWork.Time, 100), Unit(Designer, StaffPayWork.Photo, 10, StaffPayUnit.SelectedPhoto)];
        var result = PayCalculator.Calculate(World(works, rules, failed));
        Assert.Equal(1, Assert.Single(result.Lines).Work.SourceId); // the session after the failure never took place
        Assert.Equal(PayIssueCode.FailedHalfDone, Assert.Single(result.Issues).Code);
        Assert.Empty(result.Pending);

        works[2] = works[2] with { Typed = 200 }; // the Admin answered
        result = PayCalculator.Calculate(World(works, rules, failed));
        Assert.Equal((200m, "1405/10/15"), (result.Lines.Single(x => x.Kind == PayLineKind.Typed).Amount, result.Lines[1].EarnedOn));
        Assert.Empty(result.Issues);
    }

    [Fact]
    public void A_failed_project_keeps_the_percentage_of_the_money_that_stayed()
    {
        var failed = Project(1, new PayMove(PayMoveKind.Status, 4, "1405/10/15")) with { StatusId = 4, Failed = true };
        var result = PayCalculator.Calculate(World([Appointment(1, Sara, "1405/10/20", project: 1)], [Percent(Reservation, StaffPayWork.Appointment, 10)], failed)
            with { Invoices = [Invoice(1000, 0, 0, new PayReceipt("1405/10/10", 300))] });
        Assert.Equal(30, Assert.Single(result.Lines).Amount);
        Assert.Empty(result.Pending);
    }

    [Theory]
    [InlineData(StaffPayEarnWhen.ProjectStatus, PayPendingReason.StatusNotReached)]
    [InlineData(StaffPayEarnWhen.InvoicePaid, PayPendingReason.InvoiceNotPaid)]
    public void Extra_conditions_hold_the_work_back(StaffPayEarnWhen when, PayPendingReason reason)
    {
        var rule = Unit(Photographer, StaffPayWork.Time, 100) with { EarnWhen = when, ProjectStatusId = 2 };
        var world = World([Time(1, Photographer, Sara, "1405/10/05")], [rule]);
        Assert.Equal(reason, Assert.Single(PayCalculator.Calculate(world).Pending).Reason);

        world = World(world.Works, world.Rules, Project(1, new PayMove(PayMoveKind.Status, 2, "1405/10/28")) with { StatusId = 2 }) with
        { Invoices = [Invoice(1000, 0, 0, new PayReceipt("1405/10/28", 1000))] };
        Assert.Equal("1405/10/28", Assert.Single(PayCalculator.Calculate(world).Lines).EarnedOn);
    }

    [Fact]
    public void Nothing_is_calculated_before_the_studio_set_a_start_date()
        => Assert.Empty(PayCalculator.Calculate(World([Time(1, Photographer, Sara, "1405/10/05")], []) with { StartDate = null }).Issues);
}
