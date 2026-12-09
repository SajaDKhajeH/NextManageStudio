using System.Globalization;
using System.Reflection;
using Microsoft.EntityFrameworkCore.Infrastructure;
using Microsoft.EntityFrameworkCore.Migrations;
using Microsoft.EntityFrameworkCore.Migrations.Operations;
using Studio.Infrastructure.Persistence;

namespace Studio.UnitTests.ReleaseNotes;

public class ReleaseNoteMigrationTests
{
    [Fact]
    public void Every_release_note_migration_builds_its_sql()
    {
        var migrations = typeof(StudioDbContext).Assembly.GetTypes()
            .Where(t => t.IsSubclassOf(typeof(Migration)) && t.Name.StartsWith("ReleaseNotes_"))
            .ToList();

        Assert.NotEmpty(migrations);
        var culture = CultureInfo.CurrentCulture;
        CultureInfo.CurrentCulture = new CultureInfo("fa-IR");
        try
        {
            foreach (var type in migrations)
            {
                var operation = Assert.Single(((Migration)Activator.CreateInstance(type)).UpOperations);
                var sql = Assert.IsType<SqlOperation>(operation).Sql;
                Assert.Matches(@"'20\d{6}'", sql);
                // Items need their Key (stage and production match notes by it); only the one migration older than the column may lack it.
                var id = type.GetCustomAttribute<MigrationAttribute>().Id;
                if (string.CompareOrdinal(id, "20261209051758") > 0)
                    Assert.Contains("[Key]", sql);
            }
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }
}
