using Studio.Domain.Entities;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.Seed;

public static class RoleSeed
{
    public static Role GetAdminRole()
    {
        return new Role
        {
            Id = ((byte)Roles.Admin),
            Name = Roles.Admin.ToString(),
            Title = "مدیر",
            IsTeamColumn = true
        };
    }
    public static Role GetSecretaryRole()
    {
        return new Role
        {
            Id = ((byte)Roles.Secretary),
            Name = Roles.Secretary.ToString(),
            Title = "منشی",
            IsTeamColumn = true
        };
    }
    public static Role[] Get()
    {
        return
        [
            GetAdminRole(),
            new Role
            {
                Id = 2,
                Name = "DesignSupervisor",
                Title = "سرپرست طراحی",
                Active = false
            },
            new Role
            {
                Id = ((byte)Roles.Designer),
                Name = Roles.Designer.ToString(),
                Title = "طراح",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.Photographer),
                Name = Roles.Photographer.ToString(),
                Title = "عکاس",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.Videographer),
                Name = Roles.Videographer.ToString(),
                Title = "فیلمبردار",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.Editor),
                Name = Roles.Editor.ToString(),
                Title = "تدوینگر",
                IsTeamColumn = true
            },
            new Role
            {
                Id = 9,
                Name = "EditorSupervisor",
                Title = "سرپرست تدوین",
                Active = false
            },
            new Role
            {
                Id = ((byte)Roles.Helishot),
                RequiresActivation = true,
                Name = Roles.Helishot.ToString(),
                Title = "هلی شات - fpv",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.Crane),
                RequiresActivation = true,
                Name = Roles.Crane.ToString(),
                Title = "کرین",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.PhotographerInHospital),
                RequiresActivation = true,
                Name = Roles.PhotographerInHospital.ToString(),
                Title = "عکاس بیمارستان",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.Reservation),
                RequiresActivation = true,
                Name = Roles.Reservation.ToString(),
                Title = "رزرواسیون",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.Reception),
                RequiresActivation = true,
                Name = Roles.Reception.ToString(),
                Title = "پذیرش",
                IsTeamColumn = true
            },
            new Role
            {
                Id = ((byte)Roles.PhotoSelection),
                RequiresActivation = true,
                Name = Roles.PhotoSelection.ToString(),
                Title = "انتخاب عکس",
                IsTeamColumn = true
            },
            GetSecretaryRole()
        ];
    }
}
