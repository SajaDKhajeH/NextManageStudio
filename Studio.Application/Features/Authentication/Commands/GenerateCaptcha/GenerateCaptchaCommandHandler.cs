using Studio.Application.Common.Interfaces;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;

namespace Studio.Application.Features.Authentication.Commands.GenerateCaptcha;

public class GenerateCaptchaCommandHandler(
    IStudioUnitOfWork uow,
    ICurrentTenantService currentTenantService)
    : IRequestHandler<GenerateCaptchaCommand, Result<GenerateCaptchaDto>>
{
    private static Random _random = new Random();

    public async Task<Result<GenerateCaptchaDto>> Handle(GenerateCaptchaCommand request, CancellationToken ct)
    {
        // Generate random 6-digit captcha code
        string captchaCode = _random.Next(100159, 999999).ToString();

        // Create captcha image
        string captchaImage = CreateCaptchaImage(captchaCode);

        // Store in database
        var authKey = new Domain.Entities.AuthKey
        {
            Key = captchaCode,
            Authenticated = false,
            ExpirationTime = DateTime.Now.AddMinutes(10), // 10 minutes expiration
            IpAddress = request.IpAddress,
            TenantId = currentTenantService.CurrentTenant?.TenantId ?? 0,
            CreationTime = DateTime.Now,
        };

        uow.AuthKeys.Add(authKey);
        var result = await uow.SaveChangesAsync(ct);

        if (!result.Success)
            return Result<GenerateCaptchaDto>.Failed(result.Message);

        return Result<GenerateCaptchaDto>.Ok(new GenerateCaptchaDto
        {
            CaptchaId = authKey.Id,
            CaptchaImage = captchaImage
        });
    }

    private string CreateCaptchaImage(string authKey)
    {
        int height = 30;
        int width = 220;
        using Bitmap bmp = new Bitmap(width, height);
        using Graphics g = Graphics.FromImage(bmp);
        
        g.Clear(Color.White);
        g.SmoothingMode = SmoothingMode.AntiAlias;
        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
        g.PixelOffsetMode = PixelOffsetMode.HighQuality;

        // Draw each character with random positioning
        for (int i = 0; i < authKey.Length; i++)
        {
            string tmp = authKey[i].ToString();
            int x = (i * 36) + _random.Next(1, 25);
            int y = _random.Next(0, 10);
            RectangleF rectR = new RectangleF(x, y, 0, 0);
            g.DrawString(tmp, new Font("Tahoma", 14, FontStyle.Bold), Brushes.DarkOrange, rectR);
        }

        // Add noise lines
        for (int i = 0; i < 22; i++)
        {
            int x = _random.Next(5, 234);
            int y = _random.Next(5, 25);
            g.DrawLine(new Pen(Brushes.OrangeRed), new Point(x, y), new Point(x + _random.Next(1, 12), y + _random.Next(1, 12)));
            x = _random.Next(5, 234);
            y = _random.Next(10, 25);
            g.DrawLine(new Pen(Brushes.DarkOrange), new Point(x, y), new Point(x + _random.Next(1, 12), y - _random.Next(1, 12)));
        }

        g.Flush();
        
        using System.IO.MemoryStream ms = new System.IO.MemoryStream();
        bmp.Save(ms, ImageFormat.Jpeg);
        byte[] byteImage = ms.ToArray();
        string base64 = Convert.ToBase64String(byteImage);
        
        return "data:image/jpg;base64," + base64;
    }
}
