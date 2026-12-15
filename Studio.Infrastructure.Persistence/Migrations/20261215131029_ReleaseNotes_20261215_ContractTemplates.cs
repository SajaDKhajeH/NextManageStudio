using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261215_ContractTemplates : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 15),
                (ReleaseNoteCategory.Feature, "پروژه‌ها", "چاپ خودکار قرارداد مشتری",
                    "فایل Word قرارداد آتلیه را در «تنظیمات ← قالب‌های قرارداد» بارگذاری کنید تا سامانه جاهای خالی را پیدا کند. بعد از تأیید، روی هر پروژه دکمه «قرارداد» با اطلاعات همان پروژه، قرارداد پرشده را به صورت PDF یا Word می‌دهد."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
