namespace Studio.Domain.Enums;

[Flags]
public enum Roles : byte
{
    Unknown = 0,
    Admin = 1,
    DesignSupervisor = 2,
    Designer = 3,
    Photographer = 4,
    Secretary = 5,
    PhotographerInHospital = 6,
    Editor = 7,
    Videographer = 8,
    EditorSupervisor = 9,
    Helishot = 10,
    Crane = 11,

}
