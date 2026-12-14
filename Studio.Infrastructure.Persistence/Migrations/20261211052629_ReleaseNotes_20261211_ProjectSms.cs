using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_ProjectSms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Improvement, "پروژه", "نمایش پیامک‌های ارسالی پروژه",
                    "در صفحه‌ی ویرایش پروژه، پیامک‌های ارسال‌شده برای آن پروژه با متن، وضعیت (ارسال‌شده، در انتظار، ناموفق، لغو‌شده) و زمان ارسال دیده می‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
