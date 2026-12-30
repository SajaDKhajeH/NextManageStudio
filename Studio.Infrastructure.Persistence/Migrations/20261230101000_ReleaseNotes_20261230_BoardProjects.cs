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
                (ReleaseNoteCategory.Improvement, "آماده‌سازی عکس، فیلم و آلبوم", "هر صفحهٔ آماده‌سازی فقط با پروژه‌های خودش",
                    "پروژه فقط وقتی در صفحهٔ آماده‌سازی عکس، فیلم یا آلبوم می‌آید که همان بخش برای حداقل یکی از تایم‌های آن روشن باشد. اگر پروژه‌ای را در این صفحه‌ها نمی‌بینید، در ویرایش پروژه همان بخش را برای تایم آن روشن کنید."),
                (ReleaseNoteCategory.Improvement, "آماده‌سازی عکس", "«توضیحات طراح» در هر تایم",
                    "روی کارت‌های آماده‌سازی عکس، هر تایم بخش «توضیحات طراح» خودش را دارد و مثل کد عکس‌ها با یک دکمه باز می‌شود. اگر توضیحی وارد نشده باشد، «ثبت نشده» نوشته می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
