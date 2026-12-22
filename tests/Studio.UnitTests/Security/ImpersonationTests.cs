using Microsoft.Extensions.Options;
using Studio.Application.Common.Interfaces;
using Studio.Application.Features.Authentication;
using Studio.Application.Features.Authentication.Impersonation;
using Studio.Application.Features.Authentication.Queries.Login;
using Studio.Infrastructure.Services.Security;

namespace Studio.UnitTests.Security;

public class ImpersonationTests
{
    [Fact]
    public void A_platform_code_works_once()
    {
        var crypto = new TwoFactorCrypto(new Microsoft.AspNetCore.DataProtection.EphemeralDataProtectionProvider());
        var account = new PlatformOptions.Account { UserName = Guid.NewGuid().ToString("N"), TotpSecret = crypto.NewSecret() };
        var now = DateTime.UtcNow;
        var code = new OtpNet.Totp(OtpNet.Base32Encoding.ToBytes(account.TotpSecret)).ComputeTotp(now);

        Assert.False(PlatformTotp.TryUse(crypto, account, "", now));
        Assert.True(PlatformTotp.TryUse(crypto, account, code, now));
        Assert.False(PlatformTotp.TryUse(crypto, account, code, now)); // replay
    }

    [Fact]
    public void Reason_is_required()
    {
        var validator = new StartImpersonationCommandValidator();
        Assert.False(validator.Validate(new StartImpersonationCommand(1, 2, null, "  ")).IsValid);
        Assert.True(validator.Validate(new StartImpersonationCommand(1, 2, null, "ticket 42")).IsValid);
    }
}
