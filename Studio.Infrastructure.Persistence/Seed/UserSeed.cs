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
            LastName = "اصلی",
            Active = false,
            UserName = "admin",
            Password = "admin",
            Gender = Domain.Enums.Gender.Male,
            CreatedById = Guid.Empty,
            TenantId = 1,
            Deleted = true,
            CreationTime = DateTime.Parse("2025-05-09 14:26:15.017")
        };
    }
}
