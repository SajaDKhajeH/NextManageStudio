using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261214_StaffLogin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 14),
                (ReleaseNoteCategory.Improvement, "عمومی", "تغییر رمز عبور با وارد کردن رمز فعلی",
                    "برای تغییر رمز خودتان از «ویرایش رمز عبور» در منوی حساب استفاده کنید و رمز فعلی را هم وارد کنید."),
                (ReleaseNoteCategory.Improvement, "عمومی", "قواعد جدید برای رمز عبور پرسنل",
                    "رمز عبور جدید باید حداقل ۸ نویسه باشد، از رمزهای رایج نباشد و با نام کاربری یکی نباشد. رمزهای فعلی مثل قبل کار می‌کنند."),
                (ReleaseNoteCategory.Improvement, "عمومی", "کد امنیتی در صفحه‌ی ورود پرسنل",
                    "بعد از چند بار ورود ناموفق، کد امنیتی خواسته می‌شود. اگر تلاش ناموفق ادامه پیدا کند، ورود با آن نام کاربری ۱۵ دقیقه متوقف می‌شود."),
                (ReleaseNoteCategory.Improvement, "عمومی", "گزارش پیامک‌ها بدون کدهای یکبار مصرف",
                    "پیامک‌های کد یکبار مصرف دیگر در گزارش پیامک‌ها نمایش داده نمی‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
