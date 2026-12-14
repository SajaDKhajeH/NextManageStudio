using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261213_SentSmsErrorText : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 13),
                (ReleaseNoteCategory.Feature, "پیامک‌ها", "مشاهده علت خطای پیامک",
                    "در صفحه «پیام های ارسالی» کنار پیامک‌های ناموفق دکمه چشم اضافه شده است. با زدن آن متن خطای ارسال را می‌بینید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
