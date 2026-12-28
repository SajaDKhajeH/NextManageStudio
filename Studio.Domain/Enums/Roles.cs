namespace Studio.Domain.Enums;

public enum Roles : byte
{
    Unknown = 0,
    Admin = 1,
    // 2 and 9 were the design / editing supervisors, converted to Designer and Editor (never reuse the numbers).
    Designer = 3,
    Photographer = 4,
    Secretary = 5,
    PhotographerInHospital = 6,
    Editor = 7,
    Videographer = 8,
    Helishot = 10,
    Crane = 11,
    Reservation = 12,
    Reception = 13,
    PhotoSelection = 14,
}
