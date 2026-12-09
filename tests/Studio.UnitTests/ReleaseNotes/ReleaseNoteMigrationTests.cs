using System.Globalization;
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
                Assert.Matches(@"'20\d{6}'", Assert.IsType<SqlOperation>(operation).Sql);
            }
        }
        finally { CultureInfo.CurrentCulture = culture; }
    }
}
