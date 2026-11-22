using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.RateLimiting;
using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.Options;
using Studio.Api.Controllers;
using Studio.Api.Extensions;
using Studio.Api.Options;
using Studio.Application.Features.Authentication;
using System.Reflection;

namespace Studio.UnitTests.Security;

/// <summary>SEC-A02: OTP strength and rate limiting on the authentication endpoints.</summary>
public class OtpProtectionTests
{
    [Fact]
    public void Otp_codes_are_six_digits()
    {
        for (var i = 0; i < 10_000; i++)
        {
            var code = OtpPolicy.NewCode();
            Assert.InRange(code, 100_000, 999_999);
        }
    }

    [Fact]
    public void Otp_codes_are_not_trivially_repeating()
    {
        var codes = Enumerable.Range(0, 1_000).Select(_ => OtpPolicy.NewCode()).ToHashSet();
        Assert.True(codes.Count > 990, $"only {codes.Count} distinct codes in 1000 draws");
    }

    [Fact]
    public void Temporary_passwords_are_long_random_and_unambiguous()
    {
        var values = Enumerable.Range(0, 1_000).Select(_ => TemporaryPassword.New()).ToList();
        Assert.All(values, v =>
        {
            Assert.Equal(TemporaryPassword.Length, v.Length);
            Assert.True(TemporaryPassword.Length >= 8);
            Assert.DoesNotContain(v, c => "0O1lI".Contains(c));
        });
        Assert.Equal(values.Count, values.Distinct().Count());
    }

    [Fact]
    public void Verification_attempts_are_capped()
    {
        Assert.InRange(OtpPolicy.MaxVerifyAttempts, 1, 10);
        Assert.InRange(OtpPolicy.LifetimeSeconds, 30, 600);
    }

    [Fact]
    public void Every_authentication_action_is_rate_limited_by_the_auth_policy()
    {
        var controller = typeof(AuthenticationController);
        var classPolicy = controller.GetCustomAttribute<EnableRateLimitingAttribute>();
        Assert.Equal(RateLimitPolicies.Auth, classPolicy?.PolicyName);

        var actions = controller.GetMethods(BindingFlags.Public | BindingFlags.Instance | BindingFlags.DeclaredOnly)
            .Where(m => m.GetCustomAttributes().OfType<Microsoft.AspNetCore.Mvc.Routing.HttpMethodAttribute>().Any())
            .ToList();
        Assert.Contains(actions, m => m.Name == "VerifyOTP");
        Assert.Contains(actions, m => m.Name == "Login");
        Assert.All(actions, m =>
        {
            Assert.Null(m.GetCustomAttribute<DisableRateLimitingAttribute>());
            var own = m.GetCustomAttribute<EnableRateLimitingAttribute>();
            Assert.True(own is null || own.PolicyName == RateLimitPolicies.Auth, $"{m.Name} overrides the auth policy");
        });
    }

    [Fact]
    public void Auth_rate_limit_options_have_safe_defaults_and_bind_from_configuration()
    {
        var defaults = new AuthRateLimitOptions();
        Assert.InRange(defaults.PermitLimit, 1, 60);
        Assert.Equal(60, defaults.WindowSeconds);

        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["RateLimiting:Auth:PermitLimit"] = "7",
                ["RateLimiting:Auth:WindowSeconds"] = "30"
            })
            .Build();
        using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddCustomRateLimiting()
            .BuildServiceProvider();

        var bound = services.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value;
        Assert.Equal(7, bound.PermitLimit);
        Assert.Equal(30, bound.WindowSeconds);
    }

    [Fact]
    public void Invalid_rate_limit_options_fail_validation()
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?> { ["RateLimiting:Auth:PermitLimit"] = "0" })
            .Build();
        using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddCustomRateLimiting()
            .BuildServiceProvider();

        Assert.Throws<OptionsValidationException>(() => services.GetRequiredService<IOptions<AuthRateLimitOptions>>().Value);
    }
}
