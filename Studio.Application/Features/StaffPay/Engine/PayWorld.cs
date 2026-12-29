using Studio.Domain.Enums;

namespace Studio.Application.Features.StaffPay.Engine;

// Everything the calculation needs, read once and free of the database. Days are "1405/10/01", so comparing the text
// compares the days. Money is in the studio's current unit.

public sealed record PayWorld
{
    public string Today { get; init; }
    public string StartDate { get; init; }
    public long? PhotoDoneStepId { get; init; }
    public long? VideoDoneStepId { get; init; }
    public long? AlbumDoneStepId { get; init; }
    /// <summary>Order of the preparation steps and of the project statuses.</summary>
    public IReadOnlyDictionary<long, int> StepPriority { get; init; } = new Dictionary<long, int>();
    public IReadOnlyDictionary<long, int> StatusPriority { get; init; } = new Dictionary<long, int>();
    public IReadOnlyList<PayWork> Works { get; init; } = [];
    public IReadOnlyDictionary<long, PayProject> Projects { get; init; } = new Dictionary<long, PayProject>();
    public IReadOnlyList<PayInvoice> Invoices { get; init; } = [];
    public IReadOnlyList<PayRule> Rules { get; init; } = [];
}

/// <summary>What a <see cref="PayWork"/>'s id refers to.</summary>
public enum PaySource : byte { TeamRow = 1, Appointment = 2, Photo = 3, Album = 4, Video = 5 }

/// <summary>One work of one person.</summary>
public sealed record PayWork
{
    public PaySource Source { get; init; }
    public long SourceId { get; init; }
    public StaffPayWork Work { get; init; }
    public byte RoleId { get; init; }
    /// <summary>Null = nobody is named for it.</summary>
    public long? UserId { get; init; }
    public long? ProjectId { get; init; }
    public long? TimeId { get; init; }
    public long? ScheduleId { get; init; }
    /// <summary>The team row that carries the typed amount, when there is one.</summary>
    public long? TeamRowId { get; init; }
    /// <summary>Day of the session.</summary>
    public string Day { get; init; }
    /// <summary>The day whose rate applies.</summary>
    public string RateDay { get; init; }
    /// <summary>Project types, the leading one first.</summary>
    public IReadOnlyList<long> TypeIds { get; init; } = [];
    public string Title { get; init; }
    public int? Photos { get; init; }
    public int? Sheets { get; init; }
    public int? Minutes { get; init; }
    public long? ClipTypeId { get; init; }
    /// <summary>An amount set by hand; zero = none.</summary>
    public decimal Typed { get; init; }
    public bool NoPay { get; init; }
    public string ManualReason { get; init; }
    /// <summary>The day this work itself was marked done; null = only the project's step tells.</summary>
    public string DoneOn { get; init; }

    // Appointments.
    public string RegisteredOn { get; init; }
    public bool DepositRequired { get; init; }
    /// <summary>The day the deposit was paid; null = not paid.</summary>
    public string DepositOn { get; init; }
    /// <summary>The appointment's own invoice.</summary>
    public long? InvoiceId { get; init; }
}

public enum PayMoveKind : byte { Status = 1, Photo = 2, Video = 3, Album = 4 }

/// <summary>
/// The project entered a status or step on a day. <paramref name="ById"/> = the designer or editor who moved it; null = the
/// office (admin, secretary) or nobody recorded, which speaks for the whole project.
/// </summary>
public sealed record PayMove(PayMoveKind Kind, long? ToId, string Day, long? ById = null);

public sealed record PayProject
{
    public long Id { get; init; }
    public string Title { get; init; }
    public long StatusId { get; init; }
    /// <summary>In the status that ends a project successfully.</summary>
    public bool Finished { get; init; }
    public bool Failed { get; init; }
    public long? PhotoStepId { get; init; }
    public long? VideoStepId { get; init; }
    public long? AlbumStepId { get; init; }
    /// <summary>Oldest first.</summary>
    public IReadOnlyList<PayMove> Moves { get; init; } = [];
}

public sealed record PayReceipt(string Day, decimal Amount);

public sealed record PayInvoice
{
    public long Id { get; init; }
    public long? ProjectId { get; init; }
    public string Number { get; init; }
    public string Day { get; init; }
    /// <summary>The items, before discount and tax.</summary>
    public decimal Sum { get; init; }
    public decimal Discount { get; init; }
    public decimal Tax { get; init; }
    public IReadOnlyList<PayReceipt> Receipts { get; init; } = [];
    public decimal Final => Sum + Tax - Discount;
}

public sealed record PayTier(decimal Above, decimal Rate);

public sealed record PayRule
{
    public long Id { get; init; }
    public byte RoleId { get; init; }
    public StaffPayWork Work { get; init; }
    public long? UserId { get; init; }
    public long? ProjectTypeId { get; init; }
    public string EffectiveFrom { get; init; }
    public StaffPayMethod Method { get; init; }
    public StaffPayUnit Unit { get; init; } = StaffPayUnit.Job;
    public decimal Rate { get; init; }
    public StaffPayPercentBase PercentBase { get; init; } = StaffPayPercentBase.AfterDiscount;
    public StaffPayEarnWhen EarnWhen { get; init; } = StaffPayEarnWhen.WorkDone;
    public long? ProjectStatusId { get; init; }
    /// <summary>The tiers after the first (which is <see cref="Rate"/>), lowest first.</summary>
    public IReadOnlyList<PayTier> Tiers { get; init; } = [];
    public IReadOnlyDictionary<long, decimal> ClipAmounts { get; init; } = new Dictionary<long, decimal>();
}
