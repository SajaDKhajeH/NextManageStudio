namespace Studio.Application.Common.Interfaces;

/// <summary>Draws a captcha code as an image (SEC-A06). Implemented in Infrastructure; Application stays free of imaging APIs.</summary>
public interface ICaptchaImageRenderer
{
    /// <summary>A <c>data:</c> URI the frontend can put straight into an <c>&lt;img src&gt;</c>.</summary>
    string RenderDataUri(string code);
}
