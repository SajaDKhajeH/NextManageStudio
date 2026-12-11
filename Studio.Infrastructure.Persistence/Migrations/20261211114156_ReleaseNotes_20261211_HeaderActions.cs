using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_HeaderActions : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Improvement, "ظاهر سامانه", "نوار بالای صفحه مرتب‌تر شد",
                    "دکمه‌های «ثبت مشتری»، «ثبت پروژه» و «ثبت پیگیری» حالا در یک منوی «ایجاد جدید» جمع شده‌اند و «خروجی اکسل» به منوی کاربر رفته است. ابزارهای راهنما، هشدارها، به‌روزرسانی‌ها و پیگیری‌های من هم یکدست و فشرده‌تر شدند. در موبایل نوار بالا دیگر یک ردیف اضافه ندارد و فضای بیشتری برای صفحه می‌ماند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
