using System.Globalization;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.ReleaseNotes;

/// <summary>
/// Lets a migration add release notes as drafts: a platform admin reviews and publishes them on ReleaseNotesAdmin.aspx.
/// Applied migrations depend on this helper, so keep its behaviour stable.
/// </summary>
public static class ReleaseNoteDrafts
{
    public static void Add(MigrationBuilder migrationBuilder, DateTime date,
        params (ReleaseNoteCategory Category, string Area, string Title, string Description)[] items)
    {
        // Invariant: under fa-IR the same format would produce a Jalali date that SQL Server rejects at startup.
        var day = $"'{date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}'";
        var sql = $"""
            IF NOT EXISTS (SELECT 1 FROM base.ReleaseNote WHERE ReleaseDate = {day})
                INSERT INTO base.ReleaseNote (ReleaseDate) VALUES ({day});
            DECLARE @note int = (SELECT Id FROM base.ReleaseNote WHERE ReleaseDate = {day});
            DECLARE @order int = ISNULL((SELECT MAX(SortOrder) FROM base.ReleaseNoteItem WHERE ReleaseNoteId = @note), 0);

            """;

        for (var i = 0; i < items.Length; i++)
        {
            var (category, area, title, description) = items[i];
            sql += $"""
                INSERT INTO base.ReleaseNoteItem (ReleaseNoteId, Category, Area, Title, Description, Status, SortOrder)
                VALUES (@note, {(int)category}, {Text(area, ReleaseNoteItem.AreaMaxLength)}, {Text(title, ReleaseNoteItem.TitleMaxLength)}, {Text(description, ReleaseNoteItem.DescriptionMaxLength)}, {(int)ReleaseNoteStatus.Draft}, @order + {i + 1});

                """;
        }

        migrationBuilder.Sql(sql);
    }

    // Too long a text must fail in the unit tests, not when the server starts.
    private static string Text(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            throw new ArgumentException($"Release note text is empty or longer than {maxLength}: {value}");
        return $"N'{value.Replace("'", "''")}'";
    }
}
