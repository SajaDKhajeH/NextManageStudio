using System.Globalization;
using System.Security.Cryptography;
using System.Text;
using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Entities.ReleaseNotes;
using Studio.Domain.Enums;

namespace Studio.Infrastructure.Persistence.ReleaseNotes;

/// <summary>
/// Lets a migration add release notes as drafts: a platform admin reviews and publishes them on ReleaseNotesAdmin.aspx.
/// Applied migrations depend on this helper, so keep its behaviour stable.
/// <see cref="Add"/> is for migrations written before <c>ReleaseNoteItem.Key</c> existed (the column is not there yet when they run);
/// every newer migration uses <see cref="AddKeyed"/>.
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

    /// <summary>Same as <see cref="Add"/> and also stores the item's <see cref="KeyFor"/> key, so every environment gets the same key.</summary>
    public static void AddKeyed(MigrationBuilder migrationBuilder, DateTime date,
        params (ReleaseNoteCategory Category, string Area, string Title, string Description)[] items)
    {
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
                IF NOT EXISTS (SELECT 1 FROM base.ReleaseNoteItem WHERE [Key] = '{KeyFor(date, title)}')
                INSERT INTO base.ReleaseNoteItem ([Key], ReleaseNoteId, Category, Area, Title, Description, Status, SortOrder)
                VALUES ('{KeyFor(date, title)}', @note, {(int)category}, {Text(area, ReleaseNoteItem.AreaMaxLength)}, {Text(title, ReleaseNoteItem.TitleMaxLength)}, {Text(description, ReleaseNoteItem.DescriptionMaxLength)}, {(int)ReleaseNoteStatus.Draft}, @order + {i + 1});

                """;
        }

        migrationBuilder.Sql(sql);
    }

    /// <summary>Deterministic, so the same migration yields the same key on stage and production.</summary>
    public static Guid KeyFor(DateTime date, string title)
    {
        var hash = SHA256.HashData(Encoding.UTF8.GetBytes($"{date.ToString("yyyyMMdd", CultureInfo.InvariantCulture)}|{title}"));
        return new Guid(hash.AsSpan(0, 16));
    }

    // Too long a text must fail in the unit tests, not when the server starts.
    private static string Text(string value, int maxLength)
    {
        if (string.IsNullOrWhiteSpace(value) || value.Length > maxLength)
            throw new ArgumentException($"Release note text is empty or longer than {maxLength}: {value}");
        return $"N'{value.Replace("'", "''")}'";
    }
}
