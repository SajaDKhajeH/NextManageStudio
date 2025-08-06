using Studio.Domain.Entities;

namespace Studio.Infrastructure.Persistence.Seed;

internal static class UserSeed
{
    public static User GetAdmin()
    {
        return new User
        {
            Id = new Guid(SeedConstants.AdminId),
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
