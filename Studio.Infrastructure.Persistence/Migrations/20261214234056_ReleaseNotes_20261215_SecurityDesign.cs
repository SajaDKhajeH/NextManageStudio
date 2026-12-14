using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261215_SecurityDesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 15),
                (ReleaseNoteCategory.Improvement, "عمومی", "ظاهر تازه امنیت حساب",
                    "بخش «امنیت حساب» در «میز کار من» حالا هم‌شکل «پرونده من» است و رمز عبور، ورود دومرحله‌ای، دستگاه‌های فعال و ورودهای اخیر از منوی کنار صفحه انتخاب می‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
