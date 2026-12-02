namespace Studio.Domain.Enums;

/// <summary>
/// Lifecycle of a received cheque. Its payment is recorded at receipt and stays active while the cheque is
/// <see cref="Pending"/> or <see cref="Cleared"/>; it is reversed on <see cref="Bounced"/> / <see cref="Returned"/>.
/// "Overdue" is not stored — it is <see cref="Pending"/> past its due date (computed when listing).
/// </summary>
public enum ChequeStatuses : byte
{
    /// <summary>Received, not yet collected. Its payment is already recorded (the customer's debt is reduced).</summary>
    Pending = 1,
    /// <summary>Collected. Status change only — no new payment. Terminal.</summary>
    Cleared = 2,
    /// <summary>Rejected by the bank; its payment is reversed. Can be re-presented (back to Pending, payment recorded again) or handed back (Returned).</summary>
    Bounced = 3,
    /// <summary>Handed back to the customer uncollected; its payment is reversed (once). Terminal.</summary>
    Returned = 4
}

public enum ChequeHistoryActions : byte
{
    Create = 1,
    Edit = 2,
    StatusChange = 3,
    Delete = 4
}
