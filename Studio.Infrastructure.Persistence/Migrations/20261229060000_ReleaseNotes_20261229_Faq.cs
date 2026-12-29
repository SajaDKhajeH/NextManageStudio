using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_Faq : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Feature, "راهنما و پشتیبانی", "سوالات متداول در همهٔ صفحه‌ها",
                    "با دکمهٔ «سوالی دارید؟» بالای هر صفحه، سوالتان را با زبان خودتان بنویسید. جواب کوتاه را همان‌جا می‌بینید و با یک دکمه به صفحهٔ درست می‌روید."),
                (ReleaseNoteCategory.Feature, "راهنما و پشتیبانی", "پرسیدن سوال از پشتیبانی",
                    "اگر جواب سوالتان را پیدا نکردید، همان‌جا آن را برای پشتیبانی بفرستید. پاسخ در «گزارش‌های من» می‌آید."),
                (ReleaseNoteCategory.Improvement, "راهنما و پشتیبانی", "جستجوی بهتر در آموزش‌ها",
                    "جستجوی آموزش‌ها دیگر به عین عبارت نیاز ندارد و سوالی را که با کلمه‌های روزمره نوشته شده هم پیدا می‌کند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
