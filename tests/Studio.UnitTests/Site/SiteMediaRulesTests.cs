using Studio.Application.Features.Site;
using Studio.Domain.Entities;

namespace Studio.UnitTests.Site;

public class SiteMediaRulesTests
{
    private static readonly byte[] Png = [0x89, 0x50, 0x4E, 0x47, 0x0D, 0x0A, 0x1A, 0x0A, 0, 0];
    private static readonly byte[] Jpeg = [0xFF, 0xD8, 0xFF, 0xE0, 0, 0];
    private static readonly byte[] Webp = [.. "RIFF"u8, 0, 0, 0, 0, .. "WEBP"u8, 0];
    private static readonly byte[] Pdf = "%PDF-1.4 ..."u8.ToArray();
    private static readonly byte[] Script = "<svg onload=alert(1)>"u8.ToArray();

    [Theory]
    [MemberData(nameof(Accepted))]
    public void Images_are_recognized_by_their_content(byte[] bytes, string expected)
        => Assert.Equal(expected, SiteMediaRules.Check(bytes).Data);

    public static TheoryData<byte[], string> Accepted() => new() { { Png, "image/png" }, { Jpeg, "image/jpeg" }, { Webp, "image/webp" } };

    [Fact]
    public void A_disguised_file_is_refused_whatever_it_is_called()
    {
        Assert.False(SiteMediaRules.Check(Pdf).Success);
        Assert.False(SiteMediaRules.Check(Script).Success);
        Assert.Equal(SiteMediaRules.NotAnImage, SiteMediaRules.Check(Script).Message);
    }

    [Fact]
    public void Empty_and_oversized_files_are_refused()
    {
        Assert.Equal(SiteMediaRules.Empty, SiteMediaRules.Check([]).Message);
        var big = new byte[SiteMedia.MaxBytes + 1];
        Png.CopyTo(big, 0);
        Assert.Equal(SiteMediaRules.TooLarge, SiteMediaRules.Check(big).Message);
        Assert.True(SiteMediaRules.Check(big.AsSpan(0, SiteMedia.MaxBytes).ToArray()).Success);
    }

    [Fact]
    public void A_topic_holds_at_most_twelve_samples()
    {
        Assert.True(SiteMediaRules.CheckSampleCount(11).Success);
        Assert.False(SiteMediaRules.CheckSampleCount(12).Success);
    }
}
