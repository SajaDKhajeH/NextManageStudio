using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261228_StaffPay : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 28),
                (ReleaseNoteCategory.Feature, "پرسنل", "حقوق و پورسانت پرسنل (حساب آزمایشی)",
                    "مدیر برای هر نقش مشخص می‌کند حقوق چطور حساب شود: ثابت ماهانه، مبلغ برای هر کار، درصد از پرداخت مشتری یا ترکیبی از این‌ها. صفحهٔ «حقوق پرسنل» حساب هر ماه را با ریز کارها نشان می‌دهد و کارهایی را که چیزی کم دارند جدا می‌آورد. فعلاً فقط برای مقایسه با حساب خودتان است و چیزی پرداخت نمی‌شود. این امکان برای هر مجموعه جداگانه فعال می‌شود."),
                (ReleaseNoteCategory.Feature, "پروژه‌ها", "گزینهٔ «بدون دستمزد» برای تیم اجرایی",
                    "در فرم پروژه می‌توانید مشخص کنید یک نفر برای یک کار عمداً دستمزد نمی‌گیرد. اگر مبلغ را خالی بگذارید، دستمزد از نرخ‌های حقوق می‌آید."),
                (ReleaseNoteCategory.Improvement, "پروژه‌ها", "مبلغ دستمزد تیم فقط برای مدیر و منشی",
                    "طراح و تدوینگر دیگر مبلغ دستمزد همکاران را در پروژه نمی‌بینند. ذخیرهٔ پروژه توسط آن‌ها مبلغ‌های ثبت‌شده را عوض نمی‌کند."),
                (ReleaseNoteCategory.Improvement, "پروژه‌ها", "ماندن نام طراحی که از مجموعه رفته",
                    "اگر طراح عکس یا آلبوم غیرفعال شده باشد، نامش با ذخیرهٔ دوبارهٔ پروژه پاک نمی‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
