using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261215_SecurityMenu : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 15),
                (ReleaseNoteCategory.Improvement, "عمومی", "امنیت حساب به‌جای ویرایش رمز",
                    "در منوی حساب کاربری، گزینه «امنیت حساب» جای «ویرایش رمز» را گرفته است؛ تغییر رمز حالا در همین بخش از «میز کار من» انجام می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
