using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// SEC-A05: a captcha allows exactly one attempt (right or wrong), even under concurrency, and only in its tenant.
/// Opt-in (<c>STUDIO_INTEGRATION_DB</c>); inserts its own AuthKey rows and deletes them afterwards.
/// </summary>
public class CaptchaStoreIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");
    private const int Tenant = 2;

    private static StudioDbContext NewContext() => new(
        new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
        TestStudioDbContext.NoUserService, TestStudioDbContext.NoTenantService);

    private static async Task<long> InsertCaptchaAsync(string key)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            INSERT INTO base.AuthKey (TenantId, CreationTime, [Key], Authenticated, ExpirationTime, IpAddress)
            VALUES (@tenant, SYSDATETIME(), @key, 0, DATEADD(MINUTE, 10, SYSDATETIME()), 'sec-a05-test');
            SELECT CAST(SCOPE_IDENTITY() AS bigint);
            """;
        command.Parameters.AddWithValue("@tenant", Tenant);
        command.Parameters.AddWithValue("@key", key);
        return (long)(await command.ExecuteScalarAsync())!;
    }

    private static async Task CleanupAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM base.AuthKey WHERE IpAddress = 'sec-a05-test'";
        await command.ExecuteNonQueryAsync();
    }

    private static async Task<bool> ConsumeAsync(long id, string code, int tenant = Tenant)
    {
        await using var db = NewContext();
        return await new CaptchaStore(db).TryConsumeAsync(id, code, tenant, DateTime.Now, default);
    }

    [Fact]
    public async Task A_wrong_guess_burns_the_captcha()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped
        try
        {
            var id = await InsertCaptchaAsync("482915");
            Assert.False(await ConsumeAsync(id, "000000"));
            Assert.False(await ConsumeAsync(id, "482915")); // the right code no longer works
        }
        finally { await CleanupAsync(); }
    }

    [Fact]
    public async Task A_correct_code_works_once_even_under_concurrency()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        try
        {
            var id = await InsertCaptchaAsync("731604");
            var results = await Task.WhenAll(Enumerable.Range(0, 10).Select(_ => Task.Run(() => ConsumeAsync(id, "731604"))));
            Assert.Equal(1, results.Count(ok => ok));
        }
        finally { await CleanupAsync(); }
    }

    [Fact]
    public async Task Another_tenant_cannot_use_the_captcha()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;
        try
        {
            var id = await InsertCaptchaAsync("159357");
            Assert.False(await ConsumeAsync(id, "159357", tenant: Tenant + 1));
            Assert.True(await ConsumeAsync(id, "159357")); // untouched by the foreign attempt
        }
        finally { await CleanupAsync(); }
    }
}
