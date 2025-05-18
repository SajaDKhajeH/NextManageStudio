namespace Studio.Infrastructure.Persistence.Seed;

internal static class RoleUserSeed
{
    public static object[] Get()
    {
        return
        [
            new 
            { 
                UserId = UserSeed.GetAdmin().Id,
                RolesId = RoleSeed.GetAdminRole().Id
            }
        ];
    }
}
