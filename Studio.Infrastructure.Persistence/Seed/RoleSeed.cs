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
            Title = "مدیر"
        };
    }
    public static Role GetSecretaryRole()
    {
        return new Role
        {
            Id = ((byte)Roles.Secretary),
            Name = Roles.Secretary.ToString(),
            Title = "منشی"
        };
    }
    public static Role[] Get()
    {
        return
        [
            GetAdminRole(),
            new Role
            {
                Id = ((byte)Roles.DesignSupervisor),
                Name = Roles.DesignSupervisor.ToString(),
                Title = "سرپرست طراحی"
            },
            new Role
            {
                Id = ((byte)Roles.Designer),
                Name = Roles.Designer.ToString(),
                Title = "طراح"
            },
            new Role
            {
                Id = ((byte)Roles.Photographer),
                Name = Roles.Photographer.ToString(),
                Title = "عکاس"
            },
            new Role
            {
                Id = ((byte)Roles.Videographer),
                Name = Roles.Videographer.ToString(),
                Title = "فیلمبردار"
            },
            new Role
            {
                Id = ((byte)Roles.Editor),
                Name = Roles.Editor.ToString(),
                Title = "تدوینگر"
            },
            new Role
            {
                Id = ((byte)Roles.EditorSupervisor),
                Name = Roles.EditorSupervisor.ToString(),
                Title = "سرپرست تدوین"
            },
            new Role
            {
                Id = ((byte)Roles.Helishot),
                Name = Roles.Helishot.ToString(),
                Title = "هلی شات - fpv"
            },
            new Role
            {
                Id = ((byte)Roles.Crane),
                Name = Roles.Crane.ToString(),
                Title = "کرین"
            },
            GetSecretaryRole()
        ];
    }
}
