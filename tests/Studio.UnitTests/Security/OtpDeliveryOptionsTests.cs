using Microsoft.Extensions.Configuration;
using Microsoft.Extensions.DependencyInjection;
using Microsoft.Extensions.FileProviders;
using Microsoft.Extensions.Hosting;
using Microsoft.Extensions.Options;
using Studio.Api;
using Studio.Application.Features.Authentication;
using Studio.Shared.Tenancy;

namespace Studio.UnitTests.Security;

/// <summary>SEC-D04: OTPs are only ever returned in a response in Development, never because of a tenant's domain.</summary>
public class OtpDeliveryOptionsTests
{
    private sealed class Env(string name) : IHostEnvironment
    {
        public string EnvironmentName { get; set; } = name;
        public string ApplicationName { get; set; } = "Studio.Api";
        public string ContentRootPath { get; set; } = AppContext.BaseDirectory;
        public IFileProvider ContentRootFileProvider { get; set; } = new NullFileProvider();
    }

    private static OtpDeliveryOptions Resolve(string environment, bool returnCode)
    {
        var configuration = new ConfigurationBuilder()
            .AddInMemoryCollection(new Dictionary<string, string?>
            {
                ["Authentication:Otp:ReturnCodeInResponse"] = returnCode.ToString()
            })
            .Build();
        using var services = new ServiceCollection()
            .AddSingleton<IConfiguration>(configuration)
            .AddSingleton<IHostEnvironment>(new Env(environment))
            .AddOtpDelivery()
            .BuildServiceProvider();
        return services.GetRequiredService<IOptions<OtpDeliveryOptions>>().Value;
    }

    [Theory]
    [InlineData("Production")]
    [InlineData("Staging")]
    public void Returning_codes_outside_development_fails_startup(string environment)
        => Assert.Throws<OptionsValidationException>(() => Resolve(environment, returnCode: true));

    [Fact]
    public void Development_may_return_codes()
        => Assert.True(Resolve("Development", returnCode: true).ReturnCodeInResponse);

    [Fact]
    public void Default_is_to_send_sms()
        => Assert.False(Resolve("Production", returnCode: false).ReturnCodeInResponse);

    [Fact]
    public void A_tenant_domain_no_longer_switches_on_demo_mode()
        => Assert.Null(typeof(TenantContext).GetProperty("IsDemo"));
}
