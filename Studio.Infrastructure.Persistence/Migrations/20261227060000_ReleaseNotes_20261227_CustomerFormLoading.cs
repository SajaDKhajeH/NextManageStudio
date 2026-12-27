using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261227_CustomerFormLoading : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 27),
                (ReleaseNoteCategory.Improvement, "مشتریان", "نمایش وضعیت دریافت اطلاعات در فرم ویرایش مشتری",
                    "هنگام باز کردن فرم ویرایش مشتری، تا رسیدن اطلاعات پیام انتظار نمایش داده می‌شود و اطلاعات مشتری قبلی دیگر دیده نمی‌شود. اگر دریافت اطلاعات ناموفق باشد، دکمهٔ «تلاش دوباره» در همان فرم در دسترس است. ظاهر کلیدهای «مشتری فعال» و «تسویه قبل از تأیید فایل‌ها» هم با بقیهٔ صفحه‌ها یکدست شد."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
