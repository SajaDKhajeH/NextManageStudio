namespace Studio.Domain.Enums;

/// <summary>What one unit of paid work is. Together with the role it names one pay card.</summary>
public enum StaffPayWork : byte
{
    /// <summary>A person on the team of a project time (<c>ProjectStaff</c>).</summary>
    Time = 1,
    /// <summary>An appointment somebody took (<c>Schedule.ReservationPersonnelId</c>).</summary>
    Appointment = 2,
    /// <summary>The photo work of a time (<c>ProjectPhoto</c>).</summary>
    Photo = 3,
    /// <summary>An album (<c>ProjectAlbum</c>).</summary>
    Album = 4,
    /// <summary>A film (<c>ProjectVideo</c>).</summary>
    Video = 5
}

public enum StaffPayMethod : byte
{
    /// <summary>The role earns nothing per work (a fixed salary only, or nothing at all).</summary>
    None = 0,
    PerUnit = 1,
    Percent = 2,
    /// <summary>Ends an exception: from this date the more general rule applies again.</summary>
    SameAsGeneral = 3
}

public enum StaffPayUnit : byte
{
    /// <summary>The work itself: a time, an appointment, a photo job, an album, a film.</summary>
    Job = 1,
    SelectedPhoto = 2,
    Sheet = 3,
    Minute = 4
}

/// <summary>What a percentage is taken of, per invoice.</summary>
public enum StaffPayPercentBase : byte
{
    AfterDiscount = 1,
    BeforeDiscount = 2,
    AfterDiscountWithTax = 3,
    BeforeDiscountWithTax = 4
}

/// <summary>When per-unit pay is earned. A percentage is always earned as the customer pays.</summary>
public enum StaffPayEarnWhen : byte
{
    /// <summary>The session day passed; for photo, album and film: the chosen last step was reached.</summary>
    WorkDone = 1,
    /// <summary>The project reached the chosen status, too.</summary>
    ProjectStatus = 2,
    /// <summary>The project's invoices are fully paid, too.</summary>
    InvoicePaid = 3,
    /// <summary>Appointments only: the deposit was paid, or none was required.</summary>
    DepositPaid = 4
}
