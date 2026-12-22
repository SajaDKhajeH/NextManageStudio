using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261214_DepositReminder : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 14),
                (ReleaseNoteCategory.Feature, "مالی", "زمان‌بندی خودکار یادآوری لینک بیعانه",
                    "در «تنظیمات مجموعه» یک‌بار مشخص کنید یادآوری لینک بیعانه پیش‌فرض فعال باشد یا نه و چند ساعت مانده به نوبت یادآوری و لغو انجام شود. تاریخ و ساعت‌ها در تب پرداخت آنلاین خودکار پر می‌شوند و قابل تغییرند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
