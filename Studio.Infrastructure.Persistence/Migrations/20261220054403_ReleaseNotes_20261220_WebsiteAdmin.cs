using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261220_WebsiteAdmin : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 20),
                (ReleaseNoteCategory.Feature, "نوبت‌دهی", "درخواست‌های وب‌سایت برای منشی",
                    "رزروهایی که مشتریان از وب‌سایت آتلیه ثبت می‌کنند در صفحه «درخواست‌های وب‌سایت» جمع می‌شوند. منشی رسید واریز را می‌بیند و با یک دکمه آن را تأیید می‌کند تا بیعانه ثبت شود، یا رد می‌کند تا نوبت لغو و زمانش آزاد شود. تعداد درخواست‌های بررسی‌نشده کنار منو دیده می‌شود و صفحه روی گوشی هم راحت کار می‌کند."),
                (ReleaseNoteCategory.Feature, "نوبت‌دهی", "تنظیمات وب‌سایت برای مدیر",
                    "مدیر از صفحه «تنظیمات وب‌سایت» روش پرداخت، مبلغ بیعانه، مهلت نگه‌داشتن زمان، حساب‌های بانکی، نوع‌های عکاسی، نمونه‌کارها، شعبه‌ها و سالن‌ها را تنظیم می‌کند. چک‌لیست بالای صفحه نشان می‌دهد چه چیزی کم است و تا کامل‌شدن موارد ضروری وب‌سایت فعال نمی‌شود. اگر برای سالنی شیفت کاری ثبت نشده باشد هم هشدار می‌دهد."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
