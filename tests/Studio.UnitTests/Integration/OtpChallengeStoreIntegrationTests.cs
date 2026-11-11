using Microsoft.Data.SqlClient;
using Microsoft.EntityFrameworkCore;
using Studio.Infrastructure.Persistence;
using Studio.Infrastructure.Persistence.Repositories;
using Studio.UnitTests.Tenancy;

namespace Studio.UnitTests.Integration;

/// <summary>
/// SEC-A02: the OTP attempt counter and consumption are atomic against a real SQL Server. Opt-in: runs only when
/// <c>STUDIO_INTEGRATION_DB</c> holds a connection string (needs at least one <c>base.Person</c> row). Inserts one
/// OTP notification and deletes it again in <c>finally</c>.
/// </summary>
public class OtpChallengeStoreIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    private static StudioDbContext NewContext() => new(
        new DbContextOptionsBuilder<StudioDbContext>().UseSqlServer(ConnectionString).Options,
        TestStudioDbContext.NoUserService,
        TestStudioDbContext.NoTenantService);

    private static async Task<(long NotificationId, int TenantId)> InsertOtpAsync()
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = """
            DECLARE @PersonId bigint, @TenantId int;
            SELECT TOP 1 @PersonId = Id, @TenantId = TenantId FROM base.Person ORDER BY Id;
            IF @PersonId IS NULL THROW 50000, 'integration DB needs a base.Person row', 1;
            INSERT INTO base.Notification (Text, IsSms, IsEmail, Canceled, CreatedById, TenantId, PersonId, Mobile, OTPCode, SentTime, CreationTime, Deleted, OTPVerifyAttempts)
            VALUES (N'SEC-A02 integration test', 1, 0, 0, @PersonId, @TenantId, @PersonId, '09000000000', 123456, SYSDATETIME(), SYSDATETIME(), 0, 0);
            SELECT CAST(SCOPE_IDENTITY() AS bigint), @TenantId;
            """;
        await using var reader = await command.ExecuteReaderAsync();
        await reader.ReadAsync();
        return (reader.GetInt64(0), reader.GetInt32(1));
    }

    private static async Task DeleteAsync(long id)
    {
        await using var connection = new SqlConnection(ConnectionString);
        await connection.OpenAsync();
        await using var command = connection.CreateCommand();
        command.CommandText = "DELETE FROM base.Notification WHERE Id = @id";
        command.Parameters.AddWithValue("@id", id);
        await command.ExecuteNonQueryAsync();
    }

    [Fact]
    public async Task Parallel_attempts_never_exceed_the_limit_and_a_code_is_consumed_once()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return; // not configured → skipped

        var (id, tenantId) = await InsertOtpAsync();
        try
        {
            const int maxAttempts = 5;
            var attempts = await Task.WhenAll(Enumerable.Range(0, 40).Select(async _ =>
            {
                await using var db = NewContext();
                return await new OtpChallengeStore(db).TryRegisterAttemptAsync(tenantId, id, maxAttempts, default);
            }));
            Assert.Equal(maxAttempts, attempts.Count(granted => granted));

            var consumed = await Task.WhenAll(Enumerable.Range(0, 10).Select(async _ =>
            {
                await using var db = NewContext();
                return await new OtpChallengeStore(db).TryConsumeAsync(tenantId, id, 1, DateTime.Now, default);
            }));
            Assert.Equal(1, consumed.Count(ok => ok));
        }
        finally
        {
            await DeleteAsync(id);
        }
    }

    [Fact]
    public async Task Another_tenant_cannot_touch_the_code()
    {
        if (string.IsNullOrWhiteSpace(ConnectionString))
            return;

        var (id, tenantId) = await InsertOtpAsync();
        try
        {
            await using var db = NewContext();
            var store = new OtpChallengeStore(db);
            Assert.False(await store.TryRegisterAttemptAsync(tenantId + 1, id, 5, default));
            Assert.False(await store.TryConsumeAsync(tenantId + 1, id, 1, DateTime.Now, default));
            Assert.True(await store.TryConsumeAsync(tenantId, id, 1, DateTime.Now, default));
        }
        finally
        {
            await DeleteAsync(id);
        }
    }
}
