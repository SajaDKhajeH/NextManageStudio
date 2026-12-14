using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_LockScheduleTimes : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Improvement, "پروژه", "قفل ویرایش تایم‌های متصل به نوبت",
                    "در تنظیمات می‌توانید مشخص کنید تاریخ، ساعت، لوکیشن، سالن و مدت زمان تایم‌هایی که از نوبت ساخته شده‌اند در ثبت و ویرایش پروژه قابل تغییر نباشند. تایم‌های دستی همچنان قابل ویرایش هستند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
