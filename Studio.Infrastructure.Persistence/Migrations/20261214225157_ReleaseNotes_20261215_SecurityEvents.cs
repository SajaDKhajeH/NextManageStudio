using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261215_SecurityEvents : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 15),
                (ReleaseNoteCategory.Feature, "گزارش‌ها", "رویدادهای امنیتی در گزارش ورود",
                    "در «گزارش ورود کاربران» می‌توانید تغییر و بازیابی رمز، تغییرات ورود دومرحله‌ای، خروج از دستگاه‌ها و توقف موقت حساب‌ها را ببینید و فیلتر کنید."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
