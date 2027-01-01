namespace Studio.Domain.Enums;

/// <summary>What a <see cref="Entities.StaffWork.StaffEdit"/> is about. Stored as a number: never renumber.</summary>
public enum StaffEditSubject : byte
{
    Invoice = 1,
    Payment = 2,
    Cost = 3,
    Appointment = 4,
    Project = 5,
    Customer = 6,
    Followup = 7
}

public enum StaffEditKind : byte
{
    Edit = 1,
    Delete = 2
}
