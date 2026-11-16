namespace Studio.Domain.Enums;

/// <summary>
/// Lifecycle of a received cheque. Only <see cref="Cleared"/> money is a payment; "Overdue" is not stored — it is
/// <see cref="Pending"/> past its due date (computed when listing).
/// </summary>
public enum ChequeStatuses : byte
{
    /// <summary>Received, not yet collected. Not counted as a payment.</summary>
    Pending = 1,
    /// <summary>Collected into a cash/bank account; a payment transaction was recorded. Terminal.</summary>
    Cleared = 2,
    /// <summary>Rejected by the bank. Can be re-presented (back to Pending) or handed back (Returned).</summary>
    Bounced = 3,
    /// <summary>Handed back to the customer uncollected. Terminal.</summary>
    Returned = 4
}

public enum ChequeHistoryActions : byte
{
    Create = 1,
    Edit = 2,
    StatusChange = 3,
    Delete = 4
}
