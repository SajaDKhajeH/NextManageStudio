using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261213_ExecutionTeam : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 13),
                (ReleaseNoteCategory.Feature, "تیم اجرایی", "مسئولیت‌های اجرایی در تیم پروژه",
                    "می‌توانید نقش‌هایی مانند رزرواسیون، پذیرش و انتخاب عکس تعریف کنید و برای هر تایم پروژه مسئول آن‌ها را مشخص کنید. این قابلیت به‌صورت پیش‌فرض خاموش است؛ مدیر آن را از تنظیمات استودیو روشن و نقش‌ها را از اطلاعات پایه فعال می‌کند. نقش اجرایی هیچ دسترسی جدیدی به کاربر نمی‌دهد."),
                (ReleaseNoteCategory.Feature, "تیم اجرایی", "تأیید انجام‌دهنده واقعی و گزارش عملکرد پرسنل",
                    "با تعیین وضعیت‌های مرتبط برای هر نقش، هنگام تغییر وضعیت پروژه از شما پرسیده می‌شود چه کسی کار را واقعاً انجام داده است. گزارش عملکرد پرسنل این فعالیت‌های تأییدشده را نشان می‌دهد، خروجی اکسل دارد و اصلاح آن با ثبت دلیل توسط مدیر انجام می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
