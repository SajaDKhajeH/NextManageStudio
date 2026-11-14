using Studio.Application.Common.Interfaces;
using Studio.Infrastructure.Services.Security;

namespace Studio.UnitTests.Security;

public class Pbkdf2PasswordHasherTests
{
    private readonly Pbkdf2PasswordHasher _sut = new();

    [Fact]
    public void Hash_then_verify_succeeds()
    {
        var hash = _sut.Hash("S3cret!");
        Assert.Equal(PasswordVerificationOutcome.Success, _sut.Verify(hash, "S3cret!"));
    }

    [Fact]
    public void Wrong_password_fails()
    {
        var hash = _sut.Hash("S3cret!");
        Assert.Equal(PasswordVerificationOutcome.Failed, _sut.Verify(hash, "s3cret!"));
    }

    [Fact]
    public void Hash_is_salted_and_fits_the_password_column()
    {
        var a = _sut.Hash("same");
        var b = _sut.Hash("same");
        Assert.NotEqual(a, b);
        Assert.True(a.Length <= 256, $"hash length {a.Length} exceeds column size");
        Assert.True(a.Length > 59, "hash must be longer than any legacy plaintext value");
    }

    [Theory]
    [InlineData("1")]
    [InlineData("admin")]
    [InlineData("a-59-character-legacy-password-xxxxxxxxxxxxxxxxxxxxxxxxxxxx")]
    public void Legacy_plaintext_match_requests_rehash(string legacy)
        => Assert.Equal(PasswordVerificationOutcome.SuccessRehashNeeded, _sut.Verify(legacy, legacy));

    [Fact]
    public void Legacy_plaintext_mismatch_fails()
        => Assert.Equal(PasswordVerificationOutcome.Failed, _sut.Verify("1", "2"));

    [Theory]
    [InlineData(null, "x")]
    [InlineData("", "x")]
    [InlineData("", "")]
    [InlineData("1", null)]
    [InlineData("1", "")]
    public void Missing_values_fail(string? stored, string? provided)
        => Assert.Equal(PasswordVerificationOutcome.Failed, _sut.Verify(stored!, provided!));

    [Fact]
    public void Hashing_an_empty_password_is_rejected()
        => Assert.ThrowsAny<ArgumentException>(() => _sut.Hash(""));
}
