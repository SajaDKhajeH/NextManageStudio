using Studio.Application.Common.Interfaces;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Runtime.Versioning;

namespace Studio.Infrastructure.Services.Captcha;

/// <summary>
/// GDI+ captcha renderer (SEC-A06), moved out of Application with every GDI object disposed. Windows-only like
/// <c>System.Drawing.Common</c> itself; registration checks the OS. A cross-platform renderer is tracked by BUILD-02.
/// Noise/jitter uses <see cref="Random.Shared"/> (thread-safe; nothing secret depends on it — the code itself comes from
/// <c>RandomNumberGenerator</c>).
/// </summary>
[SupportedOSPlatform("windows")]
public sealed class GdiCaptchaImageRenderer : ICaptchaImageRenderer
{
    private const int Width = 220;
    private const int Height = 30;

    public string RenderDataUri(string code)
    {
        var random = Random.Shared;
        using var bmp = new Bitmap(Width, Height);
        using (var g = Graphics.FromImage(bmp))
        using (var font = new Font("Tahoma", 14, FontStyle.Bold))
        using (var codeBrush = new SolidBrush(Color.FromArgb(36, 77, 104))) // customer theme: #244d68
        using (var noiseA = new Pen(Color.FromArgb(160, 54, 115, 122))) // customer theme: #36737a, softened
        using (var noiseB = new Pen(Color.FromArgb(130, 36, 77, 104)))
        {
            g.Clear(Color.White);
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;

            for (int i = 0; i < code.Length; i++)
            {
                int x = (i * 36) + random.Next(1, 25);
                int y = random.Next(0, 10);
                g.DrawString(code[i].ToString(), font, codeBrush, new RectangleF(x, y, 0, 0));
            }

            for (int i = 0; i < 22; i++)
            {
                int x = random.Next(5, 234);
                int y = random.Next(5, 25);
                g.DrawLine(noiseA, new Point(x, y), new Point(x + random.Next(1, 12), y + random.Next(1, 12)));
                x = random.Next(5, 234);
                y = random.Next(10, 25);
                g.DrawLine(noiseB, new Point(x, y), new Point(x + random.Next(1, 12), y - random.Next(1, 12)));
            }

            g.Flush();
        }

        using var ms = new MemoryStream();
        bmp.Save(ms, ImageFormat.Jpeg);
        return "data:image/jpeg;base64," + Convert.ToBase64String(ms.ToArray());
    }
}
