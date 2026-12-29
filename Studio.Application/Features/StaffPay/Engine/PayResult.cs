using Studio.Domain.Enums;

namespace Studio.Application.Features.StaffPay.Engine;

public enum PayLineKind : byte
{
    /// <summary>Quantity × rate.</summary>
    Unit = 1,
    /// <summary>A share of what the customer paid.</summary>
    Percent = 2,
    /// <summary>The amount somebody typed for this work.</summary>
    Typed = 3,
    /// <summary>«بدون دستمزد»: zero on purpose.</summary>
    NoPay = 4,
    /// <summary>The fixed amount of the clip type.</summary>
    Clip = 5
}

/// <summary>The part of a line that falls in one tier.</summary>
public sealed record PaySegment(decimal Quantity, decimal Rate, decimal Amount);

/// <summary>Earned pay, with everything needed to explain it.</summary>
public sealed record PayLine
{
    public PayWork Work { get; init; }
    public long UserId { get; init; }
    public PayLineKind Kind { get; init; }
    public string EarnedOn { get; init; }
    /// <summary>The day the work was finished is not recorded; the session day stands in for it.</summary>
    public bool DayUnknown { get; init; }
    public StaffPayUnit Unit { get; init; }
    /// <summary>Units, or for a percentage the money it is taken of (this person's share).</summary>
    public decimal Quantity { get; init; }
    public IReadOnlyList<PaySegment> Segments { get; init; } = [];
    public decimal Amount { get; init; }
    public PayRule Rule { get; init; }
    public PayInvoice Invoice { get; init; }
    /// <summary>Percentages: how many people share it, and what the customer paid of the invoice in this month.</summary>
    public int SharedBy { get; init; } = 1;
    public decimal Received { get; init; }
}

public enum PayPendingReason : byte
{
    DayNotReached = 1,
    StepNotReached = 2,
    StatusNotReached = 3,
    InvoiceNotPaid = 4,
    DepositNotPaid = 5,
    /// <summary>The rest of a percentage: the customer has not paid it yet.</summary>
    CustomerOwes = 6,
    NoInvoice = 7
}

/// <summary>Work on its way: not earned yet. <see cref="Estimate"/> is null when it cannot be told.</summary>
public sealed record PayPending(PayWork Work, long UserId, PayPendingReason Reason, decimal? Estimate, PayRule Rule);

public enum PayIssueCode : byte
{
    /// <summary>The role has no rule for this day.</summary>
    NoRule = 1,
    NoPhotoCount = 2,
    NoSheetCount = 3,
    NoFilmLength = 4,
    /// <summary>The work is done but nobody is named for it.</summary>
    NoPerson = 5,
    /// <summary>The project failed before this work was finished: an Admin sets what is due.</summary>
    FailedHalfDone = 6,
    /// <summary>The project's team names somebody else for the booking than the appointment does.</summary>
    OtherReserver = 7
}

/// <summary>Work that is due but cannot be calculated. Never shown as zero.</summary>
public sealed record PayIssue(PayWork Work, PayIssueCode Code);

public sealed record PayResult(IReadOnlyList<PayLine> Lines, IReadOnlyList<PayPending> Pending, IReadOnlyList<PayIssue> Issues);
