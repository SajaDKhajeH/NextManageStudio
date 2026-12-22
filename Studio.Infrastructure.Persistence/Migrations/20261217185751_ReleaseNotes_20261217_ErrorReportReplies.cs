using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261217_ErrorReportReplies : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 17),
                (ReleaseNoteCategory.Feature, "عمومی", "پیگیری گزارش خطا و گفت‌وگو با پشتیبانی",
                    "گزارش‌هایی که فرستاده‌اید را با وضعیت و پاسخ پشتیبانی در «گزارش‌های من» ببینید و همان‌جا جواب بدهید. مدیر آتلیه گزارش‌های همه‌ی همکاران را می‌بیند و روی خطاهای غیرمنتظره هم دکمه‌ی گزارش سریع نمایش داده می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
