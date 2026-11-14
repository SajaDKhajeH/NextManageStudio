using Studio.Application.Features.Tenants.SeedData;

namespace Studio.UnitTests.Security;

/// <summary>SEC-A07: a new tenant's first Admin gets a random one-time password, not a shared default.</summary>
public class TenantAdminPasswordTests
{
    [Fact]
    public void Password_is_long_and_uses_only_unambiguous_characters()
    {
        for (var i = 0; i < 1_000; i++)
        {
            var password = TenantAdminPassword.New();
            Assert.Equal(TenantAdminPassword.Length, password.Length);
            Assert.DoesNotContain(password, c => "0O1lI".Contains(c) || !char.IsAsciiLetterOrDigit(c));
        }
    }

    [Fact]
    public void Passwords_are_unique()
    {
        var passwords = Enumerable.Range(0, 2_000).Select(_ => TenantAdminPassword.New()).ToHashSet();
        Assert.Equal(2_000, passwords.Count);
    }

    [Fact]
    public void Password_is_not_the_old_default()
        => Assert.NotEqual("1", TenantAdminPassword.New());
}
