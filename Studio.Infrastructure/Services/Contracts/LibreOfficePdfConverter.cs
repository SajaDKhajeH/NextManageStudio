using System.ComponentModel;
using System.Diagnostics;
using System.ComponentModel.DataAnnotations;
using Microsoft.Extensions.Logging;
using Microsoft.Extensions.Options;
using Studio.Application.Common;
using Studio.Application.Features.Contracts;

namespace Studio.Infrastructure.Services.Contracts;

public sealed class ContractPdfOptions
{
    public const string Section = "ContractPdf";
    /// <summary>مسیر soffice (LibreOffice) روی سرور؛ پیش‌فرض از PATH.</summary>
    [Required] public string SofficePath { get; set; } = "soffice";
    [Range(5, 300)] public int TimeoutSeconds { get; set; } = 30;
}

/// <summary>تبدیل docx به PDF با LibreOffice headless؛ فقط یک تبدیل هم‌زمان (soffice برای یک پروفایل ناامن است).</summary>
public sealed class LibreOfficePdfConverter(IOptions<ContractPdfOptions> options, ILogger<LibreOfficePdfConverter> logger) : IContractPdfConverter
{
    private static readonly SemaphoreSlim Gate = new(1, 1);

    public async Task<Result<byte[]>> ConvertAsync(byte[] docx, CancellationToken ct)
    {
        var opt = options.Value;
        await Gate.WaitAsync(ct);
        var dir = Path.Combine(Path.GetTempPath(), "contract-" + Guid.NewGuid().ToString("N"));
        try
        {
            Directory.CreateDirectory(dir);
            var input = Path.Combine(dir, "contract.docx");
            await File.WriteAllBytesAsync(input, docx, ct);
            var profile = new Uri(Path.Combine(dir, "profile")).AbsoluteUri;
            var psi = new ProcessStartInfo(opt.SofficePath)
            {
                RedirectStandardError = true, RedirectStandardOutput = true, UseShellExecute = false, CreateNoWindow = true
            };
            foreach (var a in new[] { "--headless", "--norestore", "--nolockcheck", $"-env:UserInstallation={profile}", "--convert-to", "pdf", "--outdir", dir, input })
                psi.ArgumentList.Add(a);

            using var proc = Process.Start(psi);
            if (proc is null) return Result<byte[]>.Failed("تبدیل به PDF اجرا نشد");
            using var cts = CancellationTokenSource.CreateLinkedTokenSource(ct);
            cts.CancelAfter(TimeSpan.FromSeconds(opt.TimeoutSeconds));
            try { await proc.WaitForExitAsync(cts.Token); }
            catch (OperationCanceledException) when (!ct.IsCancellationRequested)
            {
                try { proc.Kill(true); } catch (InvalidOperationException) { }
                logger.LogWarning("Contract PDF conversion timed out after {Seconds}s", opt.TimeoutSeconds);
                return Result<byte[]>.Failed("تبدیل به PDF بیش از حد طول کشید. می‌توانید فایل Word را دانلود کنید");
            }
            var pdf = Path.Combine(dir, "contract.pdf");
            if (proc.ExitCode != 0 || !File.Exists(pdf))
            {
                logger.LogWarning("Contract PDF conversion failed with exit code {ExitCode}", proc.ExitCode);
                return Result<byte[]>.Failed("ساخت PDF انجام نشد. می‌توانید فایل Word را دانلود کنید");
            }
            return Result<byte[]>.Ok(await File.ReadAllBytesAsync(pdf, ct));
        }
        catch (Win32Exception ex)
        {
            logger.LogError(ex, "LibreOffice (soffice) is not available at {Path}", opt.SofficePath);
            return Result<byte[]>.Failed("ساخت PDF روی این سرور فعال نیست (LibreOffice نصب نشده). فایل Word را دانلود کنید");
        }
        finally
        {
            Gate.Release();
            try { Directory.Delete(dir, true); } catch (IOException) { } catch (UnauthorizedAccessException) { }
        }
    }
}
