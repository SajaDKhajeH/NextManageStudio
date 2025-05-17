using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class UserSeed
{
    public static User GetAdmin()
    {
        return new User
        {
            Id = new Guid("8D668396-4CAB-4F58-964C-D48D764FB8CF"),
            FirstName = "مدیر",
            LastName = "سیستم",
            Active = true,
            UserName = "admin",
            Password = "1",
            Gender = Domain.Enums.Gender.Male,
            CreatedById = Guid.Empty,
            TenantId = 1,
            CreationTime = DateTime.Parse("2025-05-09 14:26:15.017")
        };
    }
    public static User GetSecretary()
    {
        return new User
        {
            Id = new Guid("98377E94-9A06-4592-8B76-45B4536839C8"),
            FirstName = "منشی",
            LastName = "سیس دار",
            Active = true,
            UserName = "m",
            Password = "1",
            Gender = Domain.Enums.Gender.Female,
            CreatedById = Guid.Empty,
            TenantId = 1,
            CreationTime = DateTime.Parse("2025-05-09 14:26:15.017")
        };
    }
    public static User[] Get()
    {
        return
        [
            GetAdmin(),
            GetSecretary()
        ];
    }
}
