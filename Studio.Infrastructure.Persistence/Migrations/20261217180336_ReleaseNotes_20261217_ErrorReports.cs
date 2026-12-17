using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261217_ErrorReports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 17),
                (ReleaseNoteCategory.Feature, "عمومی", "گزارش خطا از داخل سامانه",
                    "اگر در کار با سامانه به مشکلی برخوردید، از دکمه‌ی «گزارش خطا» در بالای صفحه آن را برای پشتیبانی بفرستید و در صورت نیاز تصویر هم پیوست کنید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
