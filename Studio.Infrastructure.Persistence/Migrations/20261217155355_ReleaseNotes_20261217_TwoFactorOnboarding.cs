using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261217_TwoFactorOnboarding : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 17),
                (ReleaseNoteCategory.Improvement, "امنیت حساب", "راه‌اندازی آسان‌تر ورود دومرحله‌ای",
                    "مدیرانی که هنوز ورود دومرحله‌ای را فعال نکرده‌اند، پس از ورود مستقیم به بخش امنیت حساب هدایت می‌شوند و مراحل فعال‌سازی را قدم‌به‌قدم می‌بینند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
