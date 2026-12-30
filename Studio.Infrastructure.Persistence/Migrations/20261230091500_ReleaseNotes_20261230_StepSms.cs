using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261230_StepSms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 30),
                (ReleaseNoteCategory.Feature, "پیامک‌ها", "پیامک خودکار مراحل آماده‌سازی",
                    "وقتی پروژه وارد یکی از مراحل آماده‌سازی عکس، فیلم یا آلبوم شود، پیامک همان مرحله حدود ۱۰ دقیقه بعد برای مشتری ارسال می‌شود. اگر پروژه در این فاصله از مرحله خارج شود، پیامک لغو می‌شود. مرحلهٔ اول و برگشت به مرحلهٔ قبل پیامک ندارند."),
                (ReleaseNoteCategory.Improvement, "اطلاعات پایه", "تنظیم پیامک هر مرحله با پیش‌نمایش",
                    "در «اطلاعات پایه»، بخش مراحل آماده‌سازی، برای هر مرحله متن پیامک و گیرنده را مشخص می‌کنید و پیش‌نمایش آن را می‌بینید. می‌توانید تعیین کنید اگر پروژه دوباره به همان مرحله رسید، پیامک باز هم ارسال شود. پیامک همهٔ مراحل در ابتدا خاموش است؛ هر کدام را لازم دارید روشن کنید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
