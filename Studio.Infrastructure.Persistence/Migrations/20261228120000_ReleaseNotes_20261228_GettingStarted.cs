using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261228_GettingStarted : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 28),
                (ReleaseNoteCategory.Feature, "شروع کار", "صفحهٔ شروع کار با سامانه",
                    "مدیر مجموعه در این صفحه می‌بیند برای ثبت نوبت، پرداخت و فاکتور چه چیزهایی باید مشخص شود، کدام انجام شده و با یک دکمه به بخش مربوط می‌رود. تا وقتی موارد ضروری کامل نشده، صفحه بعد از ورود مدیر باز می‌شود؛ می‌توانید آن را رد کنید یا باز شدن خودکارش را خاموش کنید. صفحه همیشه در منو در دسترس است."),
                (ReleaseNoteCategory.Improvement, "اطلاعات پایه", "فهرست‌های آماده برای مجموعه‌های تازه",
                    "در مجموعه‌های تازه، نحوهٔ آشنایی، علت لغو نوبت، نوع پیگیری و علت عدم موفقیت پیگیری از ابتدا چند مقدار آماده دارند و در اطلاعات پایه قابل تغییرند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
