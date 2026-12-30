using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261230_BoardProjects : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 30),
                (ReleaseNoteCategory.Improvement, "آماده‌سازی عکس و فیلم", "فقط پروژه‌های دارای عکس یا فیلم در صفحهٔ خودشان",
                    "پروژه فقط وقتی در صفحهٔ آماده‌سازی عکس یا فیلم می‌آید که همان بخش برای حداقل یکی از تایم‌های آن روشن باشد. اگر پروژه‌ای را در این صفحه‌ها نمی‌بینید، در ویرایش پروژه بخش «عکس‌ها» یا «فیلم‌ها» را برای تایم آن روشن کنید."),
                (ReleaseNoteCategory.Improvement, "آماده‌سازی عکس", "«توضیحات طراح» روی کارت پروژه",
                    "روی کارت‌های آماده‌سازی عکس، بخش «توضیحات طراح» همیشه دیده می‌شود. با زدن روی آن، توضیحات ثبت‌شده در پروژه و یادداشت‌های همکاران همان‌جا باز می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
