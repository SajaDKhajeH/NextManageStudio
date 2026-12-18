using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261218_DarkTheme : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 18),
                (ReleaseNoteCategory.Feature, "عمومی", "حالت تاریک",
                    "حالا می‌توانید با دکمه‌ی ماه و خورشید در نوار بالای صفحه بین حالت روشن و تاریک جابه‌جا شوید؛ انتخاب شما روی همین دستگاه ذخیره می‌شود و برای چشم در ساعت‌های کم‌نور راحت‌تر است."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
