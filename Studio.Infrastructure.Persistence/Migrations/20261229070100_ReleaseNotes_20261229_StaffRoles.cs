using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_StaffRoles : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Feature, "پرسنل", "نقش‌های تازه برای پرسنل",
                    "اگر برای کار شما نقش دیگری لازم است، از پشتیبانی بخواهید آن را برای مجموعهٔ شما اضافه کند. نقش تازه در مدیریت پرسنل، تیم پروژه و نرخ‌های حقوق دیده می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
