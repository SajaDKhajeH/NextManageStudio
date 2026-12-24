using Microsoft.Extensions.Options;
using Studio.Api.Helpers;
using Studio.Api.Options;

namespace Studio.UnitTests.Site;

public class SiteSessionTokensTests
{
    private sealed class Clock(DateTimeOffset now) : TimeProvider
    {
        public DateTimeOffset Now { get; set; } = now;
        public override DateTimeOffset GetUtcNow() => Now;
    }

    private static SiteSessionTokens Create(Clock clock, string secret = "0123456789-0123456789-0123456789-ab")
        => new(Options.Create(new JwtOptions { Secret = secret, Issuer = "i", Audience = "a" }), clock);

    private static Clock NewClock() => new(new DateTimeOffset(2026, 12, 20, 8, 0, 0, TimeSpan.Zero));

    [Fact]
    public void A_token_returns_the_studio_and_mobile_it_was_issued_for()
    {
        var tokens = Create(NewClock());
        var (token, expires) = tokens.Issue(7, "09121234567");

        Assert.Equal((7, "09121234567"), tokens.TryRead(token));
        Assert.Equal(new DateTime(2026, 12, 20, 8, 30, 0, DateTimeKind.Utc), expires);
    }

    [Fact]
    public void An_expired_token_is_refused()
    {
        var clock = NewClock();
        var tokens = Create(clock);
        var (token, _) = tokens.Issue(7, "09121234567");

        clock.Now = clock.Now.AddMinutes(31);
        Assert.Null(tokens.TryRead(token));
    }

    [Fact]
    public void A_changed_or_foreign_token_is_refused()
    {
        var clock = NewClock();
        var tokens = Create(clock);
        var (token, _) = tokens.Issue(7, "09121234567");
        var (other, _) = tokens.Issue(8, "09121234567");

        // the payload of another token with this token's signature, i.e. a tenant or mobile swapped in
        Assert.Null(tokens.TryRead(other.Split('.')[0] + "." + token.Split('.')[1]));
        Assert.Null(tokens.TryRead(token + "x"));
        Assert.Null(tokens.TryRead(""));
        Assert.Null(tokens.TryRead("a.b"));
        Assert.Null(tokens.TryRead(null));
        // signed with another secret (another environment)
        Assert.Null(Create(clock, "another-secret-another-secret-another-secret").TryRead(token));
    }

    [Fact]
    public void The_code_hash_is_bound_to_the_studio_and_the_mobile()
    {
        var tokens = Create(NewClock());
        var hash = tokens.HashCode(7, "09121234567", "123456");

        Assert.Equal(hash, tokens.HashCode(7, "09121234567", "123456"));
        Assert.NotEqual(hash, tokens.HashCode(8, "09121234567", "123456"));
        Assert.NotEqual(hash, tokens.HashCode(7, "09121234568", "123456"));
        Assert.NotEqual(hash, tokens.HashCode(7, "09121234567", "123457"));
    }
}
