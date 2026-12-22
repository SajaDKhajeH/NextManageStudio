using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261220_WebsiteSms : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 20),
                (ReleaseNoteCategory.Feature, "نوبت‌دهی", "پیامک‌های وب‌سایت",
                    "برای رزروهای وب‌سایت پیامک «رسید دریافت شد»، «نوبت ثبت شد» و «رد رسید» برای مشتری و پیامک «درخواست جدید» برای شماره‌هایی که مدیر تعیین می‌کند فرستاده می‌شود. متن هر پیامک را مدیر در «تنظیمات وب‌سایت» تغییر می‌دهد یا خاموش می‌کند. اگر ارسال پیامک خطا بدهد، ثبت نوبت تحت تأثیر قرار نمی‌گیرد و ارسال دوباره تلاش می‌شود."),
                (ReleaseNoteCategory.Improvement, "هشدارها", "هشدار برای درخواست‌های وب‌سایت بررسی‌نشده",
                    "در مرکز هشدارها شرط جدید «درخواست وب‌سایت بررسی‌نشده» اضافه شد تا اگر رسیدی یا درخواستی چند ساعت بدون بررسی ماند به شما خبر بدهد. همچنین نوبت‌هایی که از وب‌سایت ثبت شده و منتظر بررسی رسید یا پرداخت آنلاین هستند، دیگر هشدار اشتباه «بیعانه پرداخت نشده» نمی‌دهند."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
