using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261214_TenantFeatures : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 14),
                (ReleaseNoteCategory.Improvement, "عمومی", "نظرسنجی و باشگاه مشتریان به‌صورت امکانات اختیاری",
                    "بخش‌های «نظرسنجی» و «باشگاه مشتریان» فقط برای مجموعه‌هایی که برایشان فعال شده باشد نمایش داده می‌شوند. برای فعال‌سازی با پشتیبانی تماس بگیرید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
