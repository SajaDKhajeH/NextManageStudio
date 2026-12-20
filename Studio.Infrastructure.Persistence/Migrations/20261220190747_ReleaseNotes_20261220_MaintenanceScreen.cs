using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261220_MaintenanceScreen : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 20),
                (ReleaseNoteCategory.Improvement, "عمومی", "صفحه سبک‌تر «در حال به‌روزرسانی سیستم»",
                    "صفحه‌ای که هنگام به‌روزرسانی سامانه نشان داده می‌شود ساده و سبک شده و دیگر روی گوشی و رایانه‌های ضعیف کند نمی‌شود. رنگ‌ها و حالت روشن یا تیره آن هم با بقیه سامانه یکی است."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
