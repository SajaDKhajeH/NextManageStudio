namespace Studio.Domain.Enums;

public enum Roles : byte
{
    Unknown = 0,
    Admin = 1,
    /// <summary>Retired (now Designer); kept only so that old records still have a name.</summary>
    DesignSupervisor = 2,
    Designer = 3,
    Photographer = 4,
    Secretary = 5,
    PhotographerInHospital = 6,
    Editor = 7,
    Videographer = 8,
    /// <summary>Retired (now Editor); kept only so that old records still have a name.</summary>
    EditorSupervisor = 9,
    Helishot = 10,
    Crane = 11,
    Reservation = 12,
    Reception = 13,
    PhotoSelection = 14,
}
