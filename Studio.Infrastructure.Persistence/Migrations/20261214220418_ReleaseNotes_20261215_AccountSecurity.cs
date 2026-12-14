using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261215_AccountSecurity : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 15),
                (ReleaseNoteCategory.Feature, "عمومی", "بخش امنیت حساب",
                    "در «میز کار من» می‌توانید رمز خود را تغییر دهید، دستگاه‌هایی را که وارد حساب شما شده‌اند ببینید و از آن‌ها خارج شوید و ورودهای اخیر را بررسی کنید."),
                (ReleaseNoteCategory.Feature, "عمومی", "تغییر نقش بدون خروج",
                    "اگر چند نقش دارید، از منوی حساب کاربری بدون خروج و ورود دوباره بین نقش‌ها جابه‌جا شوید."),
                (ReleaseNoteCategory.Improvement, "عمومی", "هشدار پایان نشست",
                    "پیش از پایان نشست هشدار می‌بینید و اگر تمام شد، روی همان صفحه دوباره وارد می‌شوید و اطلاعات فرم از بین نمی‌رود."),
                (ReleaseNoteCategory.Improvement, "عمومی", "صفحه ورود روان‌تر",
                    "صفحه ورود سریع‌تر شده، خطاها همان‌جا نمایش داده می‌شوند، روشن بودن Caps Lock را یادآوری می‌کند و انتخاب نقش در همان کارت انجام می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
