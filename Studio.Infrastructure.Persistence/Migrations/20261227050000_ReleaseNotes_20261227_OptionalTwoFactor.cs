using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261227_OptionalTwoFactor : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 27),
                (ReleaseNoteCategory.Improvement, "امنیت حساب", "ورود دومرحله‌ای برای مدیر اختیاری شد",
                    "فعال‌سازی ورود دومرحله‌ای برای مدیر دیگر اجباری نیست و هنگام ورود یادآوری آن نمایش داده نمی‌شود. هر زمان خواستید، می‌توانید آن را از «امنیت حساب» در «میز کار من» فعال یا غیرفعال کنید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
