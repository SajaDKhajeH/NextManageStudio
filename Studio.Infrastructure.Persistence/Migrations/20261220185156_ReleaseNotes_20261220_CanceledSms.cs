using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261220_CanceledSms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 20),
                (ReleaseNoteCategory.Fix, "پیامک", "وضعیت «لغو شده» در پیامک‌های ارسالی",
                    "یادآورهایی که به‌خاطر تغییر یا جابه‌جایی نوبت لغو شده‌اند، در صفحه پیامک‌های ارسالی دیگر «ارسال نشده» یا «ناموفق» دیده نمی‌شوند و وضعیت «لغو شده» می‌گیرند. این پیامک‌ها در سابقه می‌مانند و گزینه حذف یا ارسال دوباره ندارند، پس دیگر خطای «فقط پیامک‌های ناموفق یا ارسال‌نشده قابل حذف هستند» نمی‌بینید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
