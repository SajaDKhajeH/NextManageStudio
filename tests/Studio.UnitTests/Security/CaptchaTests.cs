using Studio.Application.Features.Authentication.Commands.GenerateCaptcha;
using Studio.Infrastructure.Services.Captcha;

namespace Studio.UnitTests.Security;

/// <summary>SEC-A06: captcha codes are cryptographically random; rendering lives in Infrastructure.</summary>
public class CaptchaTests
{
    [Fact]
    public void Codes_are_six_digits()
    {
        for (var i = 0; i < 5_000; i++)
        {
            var code = GenerateCaptchaCommandHandler.NewCode();
            Assert.Equal(6, code.Length);
            Assert.True(code.All(char.IsAsciiDigit) && code[0] != '0', code);
        }
    }

    [Fact]
    public void Codes_do_not_repeat_in_a_short_run()
    {
        var codes = Enumerable.Range(0, 1_000).Select(_ => GenerateCaptchaCommandHandler.NewCode()).ToHashSet();
        Assert.True(codes.Count > 990, $"only {codes.Count} distinct codes in 1000 draws");
    }

    [Fact]
    public void Codes_are_safe_to_generate_concurrently()
    {
        var codes = new System.Collections.Concurrent.ConcurrentBag<string>();
        Parallel.For(0, 2_000, _ => codes.Add(GenerateCaptchaCommandHandler.NewCode()));

        Assert.All(codes, c => Assert.InRange(int.Parse(c), 100_000, 999_999));
        Assert.True(codes.Distinct().Count() > 1_900); // a corrupted shared Random degenerates to repeats
    }

    [Fact]
    public void Renderer_returns_a_jpeg_data_uri()
    {
        if (!OperatingSystem.IsWindows())
            return; // GDI+ renderer is Windows-only

        var uri = new GdiCaptchaImageRenderer().RenderDataUri("482915");

        Assert.StartsWith("data:image/jpeg;base64,", uri);
        var bytes = Convert.FromBase64String(uri["data:image/jpeg;base64,".Length..]);
        Assert.True(bytes.Length > 200);
        Assert.Equal(new byte[] { 0xFF, 0xD8 }, bytes[..2]); // JPEG magic
    }
}
