using Studio.Application.Features.Alerts;
using Studio.Domain.Enums;
using Studio.Domain.Extentions;
using Studio.Shared.Extentions;

namespace Studio.Application.Features.StaffDay;

/// <summary>One Tehran day, in each of the time bases the tables use (see <see cref="AlertTime"/>).</summary>
public sealed record StaffDayScope(DateTime Day)
{
    public string Date => Day.ToShamsi();
    public DateTime FromUtc { get; } = AlertTime.FromTehranWall(Day.Date);
    public DateTime ToUtc { get; } = AlertTime.FromTehranWall(Day.Date.AddDays(1));
    public DateTime FromLocal => FromUtc.ToLocalTime();
    public DateTime ToLocal => ToUtc.ToLocalTime();
}

public enum StaffActKind
{
    Edit, Delete, Cancel, Done,
    Appointment, Followup, FollowupClosed, Invoice, Receipt, Refund, Cost, Customer, Project, Step, Status, Return, CorrectionDone, Cheque, Photos, Note,
    /// <summary>An appointment of the day's programme; nobody recorded that it was held.</summary>
    Session
}

/// <summary>One field of an edit: the words or the amounts before and after.</summary>
public sealed record StaffChange(string Label, string From, string To, decimal? FromAmount = null, decimal? ToAmount = null);

/// <summary>One thing a person did, as it is stored; the sentences are made by <see cref="StaffDayBuilder"/>.</summary>
public sealed record StaffAct(long UserId, DateTime AtUtc, StaffActKind Kind)
{
    public StaffEditSubject? Subject { get; init; }
    public long SubjectId { get; init; }
    /// <summary>Invoice number, type of an expense, a follow-up or a payment.</summary>
    public string Name { get; init; }
    public string Text { get; init; }
    public decimal? Amount { get; init; }
    public long? FamilyId { get; init; }
    public string Customer { get; init; }
    public long? ProjectId { get; init; }
    public string ProjectCode { get; init; }
    public ProductionTransitionKind? Board { get; init; }
    public long? FromId { get; init; }
    public string From { get; init; }
    public string To { get; init; }
    public bool Backward { get; init; }
    public bool BySupport { get; init; }
    public int Count { get; init; } = 1;
    public IReadOnlyList<StaffChange> Changes { get; init; } = [];
}

public sealed record StaffRoleFact(byte Id, string Title);

public sealed record StaffPerson(long UserId, string Name, bool Active, IReadOnlyList<StaffRoleFact> Roles)
{
    public bool IsAdmin => Roles.Any(x => x.Id == (byte)Domain.Enums.Roles.Admin);
    public bool CanSignIn => Active && Roles.Any(x => ((Domain.Enums.Roles)x.Id).LoginScope() != LoginScope.None);
}

/// <param name="FirstUtc">First sign-in of the day.</param>
/// <param name="OpenSinceUtc">An earlier sign-in whose session was still open on that day.</param>
/// <param name="SeenThatDay">That open session was last used on the day itself.</param>
/// <param name="LastUtc">The last sign-in up to the end of the day.</param>
public sealed record StaffPresence(DateTime? FirstUtc, DateTime? OpenSinceUtc, bool SeenThatDay, DateTime? LastUtc);

public sealed record StaffDayFacts(IReadOnlyList<StaffPerson> People, IReadOnlyDictionary<long, StaffPresence> Presence, IReadOnlyList<StaffAct> Acts, DateTime? EditsSinceUtc);

/// <summary>Everything the staff of the studio recorded on one day. What the system did by itself (website, flows, online payment) is not in it.</summary>
public interface IStaffDayReader
{
    Task<StaffDayFacts> ReadAsync(StaffDayScope scope, CancellationToken ct);
}
