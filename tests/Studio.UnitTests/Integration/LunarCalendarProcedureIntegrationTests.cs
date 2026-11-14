using Microsoft.Data.SqlClient;

namespace Studio.UnitTests.Integration;

/// <summary>
/// PERSIST-06, opt-in, read-only: the procedure no longer converts Shamsi strings as Gregorian dates — a window that
/// starts on Shamsi day 31 of month 2 used to fail with "Conversion failed" (Msg 241) for the whole tenant.
/// </summary>
public class LunarCalendarProcedureIntegrationTests
{
    private static readonly string? ConnectionString = Environment.GetEnvironmentVariable("STUDIO_INTEGRATION_DB");

    [Theory]
    [InlineData("1405/02/31", "2026-05-25", "1405/03/04")] // day 31 of a month that has no Gregorian 31st, wrapping window
    [InlineData("1405/08/22", "2026-11-20", "1405/08/29")] // window inside one month
    public async Task Runs_for_any_shamsi_window(string todaySh, string nextDays, string nextDaysSh)
    {
        if (string.IsNullOrWhiteSpace(ConnectionString)) return;

        await using var conn = new SqlConnection(ConnectionString);
        await conn.OpenAsync();
        await using var cmd = new SqlCommand("base.usp_FamilyChild_LunarCalendar", conn) { CommandType = System.Data.CommandType.StoredProcedure };
        cmd.Parameters.AddWithValue("@TenantId", 2);
        cmd.Parameters.AddWithValue("@TodaySh", todaySh);
        cmd.Parameters.AddWithValue("@NextNDays", DateTime.Parse(nextDays));
        cmd.Parameters.AddWithValue("@NextNDaysSh", nextDaysSh);

        await using var reader = await cmd.ExecuteReaderAsync();
        while (await reader.ReadAsync())
        {
            var birthDate = reader.GetString(reader.GetOrdinal("BirthDate"));
            Assert.Matches(@"^\d{4}/\d{2}/\d{2}$", birthDate);
        }
    }
}
