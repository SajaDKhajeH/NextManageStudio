using System.Collections.Concurrent;
using System.Security.Authentication;
using System.Security.Cryptography;
using System.Text;
using FluentFTP;
using FluentFTP.Exceptions;
using Microsoft.Extensions.Caching.Memory;
using Microsoft.Extensions.Logging;
using Studio.Application.Common;
using Studio.Application.Features.ProjectPhotos;

namespace Studio.Infrastructure.Services.FileUpload;

/// <summary>
/// Project photos on each studio's own FTP host. Connections are kept for a short while and never shared between
/// studios: the pool, like the cache of small images, is keyed by the tenant.
/// </summary>
public sealed class FtpTenantFileStorage : ITenantFileStorage, IDisposable
{
    /// <summary>Shared hosts often allow only a few connections per account.</summary>
    private const int MaxConnections = 4;
    private const int CacheBytes = 64 * 1024 * 1024;
    private static readonly TimeSpan IdleLimit = TimeSpan.FromSeconds(40), QueueLimit = TimeSpan.FromSeconds(30);

    private sealed class Pool
    {
        public readonly SemaphoreSlim Slots = new(MaxConnections);
        public readonly ConcurrentStack<(AsyncFtpClient Client, DateTime Since)> Idle = new();
    }

    private readonly ConcurrentDictionary<string, Pool> _pools = new();
    private readonly MemoryCache _cache = new(new MemoryCacheOptions { SizeLimit = CacheBytes });
    private readonly ILogger<FtpTenantFileStorage> _logger;
    private readonly Timer _sweeper;

    public FtpTenantFileStorage(ILogger<FtpTenantFileStorage> logger)
    {
        _logger = logger;
        _sweeper = new Timer(_ => Sweep(), null, IdleLimit, IdleLimit);
    }

    public async Task<Result> CheckAsync(StorageConnection connection, CancellationToken ct)
    {
        var probe = Encoding.ASCII.GetBytes(Guid.NewGuid().ToString("N"));
        var path = $"{connection.Root}/check-{Guid.NewGuid():N}.tmp";
        try
        {
            using var client = NewClient(connection);
            await client.Connect(ct);
            await UploadAsync(client, probe, path, ct);
            var back = await client.DownloadBytes(path, ct);
            await client.DeleteFile(path, ct);
            if (back is null || !back.AsSpan().SequenceEqual(probe))
                return Result.Failed("فایل آزمایشی روی هاست درست خوانده نشد");
            await CloseToWebAsync(client, connection, ct);
            await client.Disconnect(ct);
            return Result.Ok();
        }
        catch (Exception e) when (IsHostFailure(e, ct))
        {
            _logger.LogWarning(e, "The photo host of tenant {TenantId} failed its check", connection.TenantId);
            return Result.Failed(e switch
            {
                FtpAuthenticationException => "نام کاربری یا رمز FTP درست نیست",
                AuthenticationException or FtpSecurityNotAvailableException or FtpInvalidCertificateException =>
                    "اتصال امن برقرار نشد. نام اصلی سرور هاست را به جای IP بنویسید، یا اگر هاست FTPS ندارد «اتصال امن» را خاموش کنید",
                FtpCommandException => "ورود به هاست انجام شد، ولی اجازه نوشتن در پوشه داده نشد",
                _ => "هاست پاسخ نداد. نشانی، پورت و باز بودن FTP را بررسی کنید"
            });
        }
    }

    public async Task<bool> WriteAsync(StorageConnection connection, string path, byte[] content, CancellationToken ct)
        => await RunAsync(connection, "write", async client =>
        {
            await UploadAsync(client, content, $"{connection.Root}/{path}", ct);
            return true;
        }, ct);

    public async Task<byte[]?> ReadAsync(StorageConnection connection, string path, bool cache, CancellationToken ct)
    {
        var key = (connection.TenantId, path);
        if (cache && _cache.TryGetValue(key, out byte[]? known))
            return known;
        var content = await RunAsync(connection, "read", async client => await client.DownloadBytes($"{connection.Root}/{path}", ct), ct);
        if (cache && content is { Length: > 0 })
            _cache.Set(key, content, new MemoryCacheEntryOptions { Size = content.Length, SlidingExpiration = TimeSpan.FromMinutes(20) });
        return content;
    }

    public async Task<bool> DeleteAsync(StorageConnection connection, string path, CancellationToken ct)
    {
        _cache.Remove((connection.TenantId, path));
        return await RunAsync(connection, "delete", async client =>
        {
            var full = $"{connection.Root}/{path}";
            if (await client.FileExists(full, ct))
                await client.DeleteFile(full, ct);
            return true;
        }, ct);
    }

    private static async Task UploadAsync(AsyncFtpClient client, byte[] content, string path, CancellationToken ct)
    {
        if (await client.UploadBytes(content, path, FtpRemoteExists.Overwrite, createRemoteDir: true, token: ct) != FtpStatus.Success)
            throw new IOException("The host did not accept the file.");
    }

    /// <summary>
    /// If the folder is inside the public part of a web host, visitors still get nothing: rules for Apache and IIS. Best
    /// effort, because some hosts refuse such names. The random file names and the advice on the page remain.
    /// </summary>
    private async Task CloseToWebAsync(AsyncFtpClient client, StorageConnection connection, CancellationToken ct)
    {
        const string apache = "<IfModule mod_authz_core.c>\nRequire all denied\n</IfModule>\n<IfModule !mod_authz_core.c>\nOrder allow,deny\nDeny from all\n</IfModule>\n";
        const string iis = "<?xml version=\"1.0\"?>\n<configuration><system.webServer><handlers><clear /></handlers></system.webServer></configuration>\n";
        foreach (var (name, text) in new[] { (".htaccess", apache), ("web.config", iis) })
        {
            try
            {
                await UploadAsync(client, Encoding.ASCII.GetBytes(text), $"{connection.Root}/{name}", ct);
            }
            catch (Exception e) when (IsHostFailure(e, ct))
            {
                _logger.LogWarning("The photo host of tenant {TenantId} refused {FileName}", connection.TenantId, name);
            }
        }
    }

    private async Task<T?> RunAsync<T>(StorageConnection connection, string action, Func<AsyncFtpClient, Task<T>> work, CancellationToken ct)
    {
        var pool = _pools.GetOrAdd(PoolKey(connection), _ => new Pool());
        if (!await pool.Slots.WaitAsync(QueueLimit, ct))
        {
            _logger.LogWarning("Photo host of tenant {TenantId} is busy: {Action} gave up waiting", connection.TenantId, action);
            return default;
        }
        try
        {
            // A kept connection may have been closed by the host: one more try, on a new one.
            while (true)
            {
                var reused = TryTakeIdle(pool, out var client);
                client ??= NewClient(connection);
                try
                {
                    if (!reused)
                        await client.Connect(ct);
                    var result = await work(client);
                    pool.Idle.Push((client, DateTime.UtcNow));
                    return result;
                }
                catch (Exception e)
                {
                    client.Dispose();
                    if (!IsHostFailure(e, ct))
                        throw;
                    if (reused)
                        continue;
                    _logger.LogWarning(e, "Photo host of tenant {TenantId} failed to {Action} a file", connection.TenantId, action);
                    return default;
                }
            }
        }
        finally
        {
            pool.Slots.Release();
        }
    }

    private static bool TryTakeIdle(Pool pool, out AsyncFtpClient? client)
    {
        while (pool.Idle.TryPop(out var idle))
        {
            if (DateTime.UtcNow - idle.Since < IdleLimit && idle.Client.IsConnected)
            {
                client = idle.Client;
                return true;
            }
            idle.Client.Dispose();
        }
        client = null;
        return false;
    }

    /// <summary>Everything but the caller's own cancellation and mistakes of this code.</summary>
    private static bool IsHostFailure(Exception e, CancellationToken ct)
        => !ct.IsCancellationRequested && e is FtpException or IOException or TimeoutException or System.Net.Sockets.SocketException
            or AuthenticationException or OperationCanceledException;

    /// <summary>Changes with the password, so a connection opened with the old one is not used again.</summary>
    private static string PoolKey(StorageConnection c)
        => $"{c.TenantId}:" + Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes($"{c.Host}\n{c.Port}\n{c.UserName}\n{c.Password}\n{c.UseTls}")));

    private static AsyncFtpClient NewClient(StorageConnection c) => new(c.Host, c.UserName, c.Password, c.Port, new FtpConfig
    {
        EncryptionMode = c.UseTls ? FtpEncryptionMode.Explicit : FtpEncryptionMode.None,
        ValidateAnyCertificate = false,
        ConnectTimeout = 10_000,
        ReadTimeout = 20_000,
        DataConnectionConnectTimeout = 10_000,
        DataConnectionReadTimeout = 20_000,
        RetryAttempts = 1,
        LogHost = false,
        LogUserName = false,
        LogPassword = false
    });

    private void Sweep()
    {
        foreach (var pool in _pools.Values)
        {
            var kept = new List<(AsyncFtpClient Client, DateTime Since)>();
            while (pool.Idle.TryPop(out var idle))
            {
                if (DateTime.UtcNow - idle.Since < IdleLimit)
                    kept.Add(idle);
                else
                    idle.Client.Dispose();
            }
            foreach (var idle in kept)
                pool.Idle.Push(idle);
        }
    }

    public void Dispose()
    {
        _sweeper.Dispose();
        foreach (var pool in _pools.Values)
            while (pool.Idle.TryPop(out var idle))
                idle.Client.Dispose();
        _cache.Dispose();
    }
}
