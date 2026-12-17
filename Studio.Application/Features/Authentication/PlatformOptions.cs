namespace Studio.Application.Features.Authentication;

/// <summary>
/// Accounts of the people who run the platform (tenant management, release notes). They live in server configuration,
/// not in any studio's database, so no studio Admin can see, reset or grant them, and they have no studio data access.
/// Set on the server (appsettings.Production.json / environment), never in a committed appsettings file.
/// </summary>
public sealed class PlatformOptions
{
    public const string SectionName = "Platform";

    /// <summary>Role claim of a platform account's token. No studio role row has this name.</summary>
    public const string RoleName = "SystemAdmin";

    /// <summary><c>UserRoleId</c> claim of a platform token: not a database row, and not the customer value 0.</summary>
    public const long UserRoleId = -1;

    public List<Account> Admins { get; set; } = [];

    public Account Find(string userName) => string.IsNullOrWhiteSpace(userName)
        ? null
        : Admins.FirstOrDefault(x => string.Equals(x.UserName, userName.Trim(), StringComparison.OrdinalIgnoreCase));

    public sealed class Account
    {
        public string UserName { get; set; }

        /// <summary>A hash produced by <c>IPasswordHasher</c>; a clear-text value is never accepted.</summary>
        public string PasswordHash { get; set; }

        public string FullName { get; set; }

        /// <summary>Base32 secret of the authenticator app. When set, signing in needs its code.</summary>
        public string TotpSecret { get; set; }
    }
}
