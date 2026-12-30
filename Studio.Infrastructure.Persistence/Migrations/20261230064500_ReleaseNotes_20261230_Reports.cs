using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261230_Reports : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 30),
                (ReleaseNoteCategory.Feature, "گزارش‌های مدیریتی", "همهٔ گزارش‌های آتلیه در یک صفحه",
                    "صفحهٔ «گزارش‌های مدیریتی» از نو ساخته شد و پنج بخش دارد: خلاصه، مالی، پروژه‌ها، نوبت‌ها و پرسنل. ماه، فصل، سال یا بازهٔ دلخواه را انتخاب کنید و آن را با دورهٔ قبل یا سال قبل مقایسه کنید. روی هر عدد که بزنید، فهرست پشت آن باز می‌شود و هر بخش خروجی اکسل دارد."),
                (ReleaseNoteCategory.Feature, "گزارش‌های مدیریتی", "سود هر پروژه",
                    "سود هر پروژه از فاکتور مشتری منهای دستمزد پرسنل، تجهیزات و هزینه‌های وصل‌شده به آن پروژه حساب می‌شود. اگر هزینه‌ای وارد نشده باشد، پروژه علامت «ناقص» می‌گیرد و نوشته می‌شود چه چیزی کم است."),
                (ReleaseNoteCategory.Feature, "هزینه‌ها", "انتخاب پروژه برای هزینه",
                    "هنگام ثبت هزینه می‌توانید پروژهٔ مربوط به آن را هم انتخاب کنید، مثلاً برای چاپ آلبوم یک مشتری. این انتخاب اختیاری است و هزینه در سود همان پروژه حساب می‌شود."),
                (ReleaseNoteCategory.Improvement, "دسترسی پرسنل", "دسترسی به گزارش‌های مدیریتی",
                    "مدیر می‌تواند از دسترسی منوها در صفحهٔ پرسنل، «گزارش‌های مدیریتی» را برای هر نفر باز کند. هر کس این صفحه را داشته باشد، همهٔ بخش‌های آن را می‌بیند، از جمله دستمزدها و سود پروژه‌ها."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
