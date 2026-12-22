using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261219_HelpDrawer : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 19),
                (ReleaseNoteCategory.Feature, "عمومی", "راهنمای جدید هر صفحه",
                    "دکمه‌ی «راهنما» در بالای صفحه (یا کلید F1) حالا آموزش همان صفحه را در یک پنل کناری نشان می‌دهد؛ با جستجو در همه‌ی آموزش‌ها و صفحه‌ی «مرکز راهنما». اگر آموزشی برای صفحه‌ای هنوز آماده نباشد، همین را به شما می‌گوید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
