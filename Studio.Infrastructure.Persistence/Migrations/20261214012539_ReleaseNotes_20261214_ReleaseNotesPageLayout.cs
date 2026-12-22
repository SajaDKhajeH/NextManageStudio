using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261214_ReleaseNotesPageLayout : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 14),
                (ReleaseNoteCategory.Fix, "عمومی", "چیدمان صفحه‌ی «به‌روزرسانی‌های سامانه»",
                    "محتوای صفحه‌ی «به‌روزرسانی‌های سامانه» دیگر به سمت راست نمی‌چسبد و فاصله‌ی آن از دو طرف مانند صفحه‌ی مشتریان است."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
