using System.Text.RegularExpressions;
using Studio.Application.Features.ProjectWorker.StepSms;
using Studio.Domain.Entities.Flows;
using Studio.Domain.Enums;

namespace Studio.Application.Features.Flows;

/// <summary>What one flow may hold and when two flows contradict each other. Pure: no reads.</summary>
public static partial class FlowRules
{
    /// <summary>A card or a payment entered by mistake can be taken back before anybody hears of it.</summary>
    public const int SmsDelayMinutes = StepSmsRules.DelayMinutes;
    public const int MaxFlows = 100;

    public static class Keys
    {
        public const string Family = NotificationTemplateKeyWords.FamilyTitle;
        public const string Step = StepSmsRules.StepTitleKey;
        public const string Status = "{{وضعیت پروژه}}";
        public const string ProjectCode = "{{کد پروژه}}";
        public const string ProjectType = "{{نوع پروژه}}";
        public const string Date = NotificationTemplateKeyWords.Schedule.Date;
        public const string Time = NotificationTemplateKeyWords.Schedule.Time;
        /// <summary>Filled in per person by the SMS worker.</summary>
        public const string Person = NotificationTemplateKeyWords.PersonTitle;
    }

    [GeneratedRegex(@"\{\{[^{}]*\}\}")]
    private static partial Regex Placeholder();

    public static bool OfSchedule(FlowTrigger trigger) => trigger is FlowTrigger.DepositPaid or FlowTrigger.ScheduleCanceled;

    public static bool HasCurrentStatus(FlowTrigger trigger)
        => trigger is FlowTrigger.StepReached or FlowTrigger.AllWorkDone or FlowTrigger.ScheduleCanceled;

    public static FlowActionKind[] Actions(FlowTrigger trigger) => trigger switch
    {
        FlowTrigger.DepositPaid =>
            [FlowActionKind.CreateProject, FlowActionKind.ChangeStatus, FlowActionKind.Alert, FlowActionKind.CustomerSms, FlowActionKind.StaffSms],
        FlowTrigger.ScheduleCanceled =>
            [FlowActionKind.ChangeStatus, FlowActionKind.FailProject, FlowActionKind.Alert, FlowActionKind.CustomerSms, FlowActionKind.StaffSms],
        _ => [FlowActionKind.ChangeStatus, FlowActionKind.Alert, FlowActionKind.CustomerSms, FlowActionKind.StaffSms]
    };

    public static string[] KeysOf(FlowTrigger trigger, FlowActionKind action)
    {
        List<string> keys = [Keys.Family, Keys.ProjectType];
        if (trigger == FlowTrigger.StepReached) keys.Add(Keys.Step);
        if (OfSchedule(trigger)) keys.AddRange([Keys.Date, Keys.Time]);
        else keys.AddRange([Keys.Status, Keys.ProjectCode]);
        if (action == FlowActionKind.StaffSms) keys.Add(Keys.Person);
        return [.. keys];
    }

    /// <summary>Null when the flow makes sense by itself; ids are checked against the studio elsewhere.</summary>
    public static string Invalid(Flow flow)
    {
        if (string.IsNullOrWhiteSpace(flow.Title))
            return "برای روند یک نام بنویسید";
        if (flow.Title.Length > Flow.TitleMaxLength)
            return $"نام روند نباید بیشتر از {Flow.TitleMaxLength} نویسه باشد";
        if (!Enum.IsDefined(flow.Trigger))
            return "مشخص کنید روند چه وقتی اجرا شود";
        if (flow.Trigger == FlowTrigger.StepReached && flow.StepId is not > 0)
            return "مشخص کنید کار به کدام مرحله برسد";
        if (flow.Trigger == FlowTrigger.StatusReached && flow.StatusId is not > 0)
            return "مشخص کنید پروژه به کدام وضعیت برسد";
        if (flow.MinDeposit is < 0)
            return "حداقل بیعانه نمی‌تواند منفی باشد";
        if (flow.Actions.Count == 0)
            return "دست‌کم یک کار برای بخش «آن‌وقت» انتخاب کنید";
        if (flow.Actions.GroupBy(x => x.Kind).Any(x => x.Count() > 1) || flow.Actions.Any(x => !Actions(flow.Trigger).Contains(x.Kind)))
            return "کارهای انتخاب‌شده با زمان اجرای این روند جور نیست";
        if (flow.Actions.Any(x => x.Kind == FlowActionKind.ChangeStatus) && flow.Actions.Any(x => x.Kind == FlowActionKind.FailProject))
            return "«تغییر وضعیت پروژه» و «ناموفق کردن پروژه» را نمی‌شود با هم انتخاب کرد؛ یکی را بردارید";
        return flow.Actions.Select(x => Invalid(flow, x)).FirstOrDefault(x => x != null);
    }

    private static string Invalid(Flow flow, FlowAction action)
    {
        switch (action.Kind)
        {
            case FlowActionKind.ChangeStatus:
                if (action.StatusId is not > 0)
                    return "مشخص کنید پروژه به کدام وضعیت برود";
                return flow.Trigger == FlowTrigger.StatusReached && flow.StatusId == action.StatusId
                    ? "پروژه از قبل در همین وضعیت است؛ وضعیت دیگری انتخاب کنید" : null;
            case FlowActionKind.FailProject:
                return action.ReasonId is > 0 ? null : "علت ناموفق شدن پروژه را انتخاب کنید";
            case FlowActionKind.CreateProject:
                return null;
        }

        var name = ActionTitle(action.Kind);
        if (action.Kind != FlowActionKind.Alert && string.IsNullOrWhiteSpace(action.Text))
            return $"متن «{name}» را بنویسید";
        if (action.Text?.Length > FlowAction.TextMaxLength || action.Kind == FlowActionKind.Alert && action.Text?.Length > AlertTextMaxLength)
            return $"متن «{name}» خیلی طولانی است";
        var unknown = Placeholder().Matches(action.Text ?? "").Select(x => x.Value).Except(KeysOf(flow.Trigger, action.Kind)).FirstOrDefault();
        if (unknown != null)
            return $"کلید {unknown} در متن «{name}» این روند پر نمی‌شود؛ آن را بردارید";
        if (action.Kind == FlowActionKind.CustomerSms && !action.ToFather && !action.ToMother)
            return "مشخص کنید پیامک برای آقا، خانم یا هر دو ارسال شود";
        if (action.Kind == FlowActionKind.StaffSms && !action.ToManagers && !action.ToSecretaries && !action.ToWorkers && action.UserIds.Count == 0)
            return "مشخص کنید پیامک پرسنل برای چه کسانی ارسال شود";
        return action.ToWorkers && OfSchedule(flow.Trigger) ? "در روندهای نوبت، «مسئول کار» قابل انتخاب نیست" : null;
    }

    /// <summary>Leaves room for the reason in <c>Alert.Detail</c>.</summary>
    public const int AlertTextMaxLength = 400;

    public static string ActionTitle(FlowActionKind kind) => kind switch
    {
        FlowActionKind.CreateProject => "ساخت پروژه از نوبت",
        FlowActionKind.ChangeStatus => "تغییر وضعیت پروژه",
        FlowActionKind.FailProject => "ناموفق کردن پروژه",
        FlowActionKind.Alert => "هشدار",
        FlowActionKind.CustomerSms => "پیامک به مشتری",
        _ => "پیامک به پرسنل"
    };

    // ---- contradictions -------------------------------------------------------------------------------------------------

    /// <summary>
    /// The first of <paramref name="others"/> that can run at the same moment for the same project and would put it in another
    /// status (owner's decision: refused when saved). Compare only flows that are on.
    /// </summary>
    /// <param name="lastSteps">The last step of each board: reaching it may also finish all the work of the project.</param>
    public static Flow Contradicts(Flow flow, IEnumerable<Flow> others, IReadOnlySet<long> lastSteps)
        => Target(flow) is not { } target
            ? null
            : others.FirstOrDefault(x => x.Id != flow.Id && Target(x) is { } other && other != target && CanMeet(flow, x, lastSteps));

    /// <summary>Where the flow puts the project: a status, or 0 for «ناموفق». Null when it leaves the status alone.</summary>
    private static long? Target(Flow flow)
        => flow.Actions.Any(x => x.Kind == FlowActionKind.FailProject) ? 0 : flow.Actions.FirstOrDefault(x => x.Kind == FlowActionKind.ChangeStatus)?.StatusId;

    private static bool CanMeet(Flow a, Flow b, IReadOnlySet<long> lastSteps)
        => Overlap(a.ProjectTypeIds, b.ProjectTypeIds) && Overlap(a.CurrentStatusIds, b.CurrentStatusIds) && SameMoment(a, b, lastSteps);

    private static bool SameMoment(Flow a, Flow b, IReadOnlySet<long> lastSteps)
    {
        if (a.Trigger != b.Trigger)
            return Ends(a, b) || Ends(b, a);
        return a.Trigger switch
        {
            FlowTrigger.StepReached => a.StepId == b.StepId,
            FlowTrigger.StatusReached => a.StatusId == b.StatusId,
            _ => true
        };

        bool Ends(Flow step, Flow all)
            => step.Trigger == FlowTrigger.StepReached && all.Trigger == FlowTrigger.AllWorkDone && lastSteps.Contains(step.StepId ?? 0);
    }

    private static bool Overlap(IReadOnlyCollection<long> a, IReadOnlyCollection<long> b) => a.Count == 0 || b.Count == 0 || a.Intersect(b).Any();
}
