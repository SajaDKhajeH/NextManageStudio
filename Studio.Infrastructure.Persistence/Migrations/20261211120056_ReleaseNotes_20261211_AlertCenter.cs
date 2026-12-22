using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_AlertCenter : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Feature, "هشدارها", "مرکز هشدارهای هوشمند",
                    "از «مرکز هشدارها» می‌توانید قانون بسازید تا سیستم خودش مواردی مثل بدهی مشتری بعد از آخرین پروژه، ماندن طولانی پروژه در یک وضعیت، پیگیری‌های عقب‌افتاده یا بدون اقدام بعدی و نوبت‌های بدون بیعانه را پیدا کند و هشدار دهد. مدیر می‌تواند هر قانون و هر دسته را جدا روشن یا خاموش کند و دسترسی تغییر قوانین را به منشی بدهد."),
                (ReleaseNoteCategory.Feature, "هشدارها", "پیامک هشدار به کارکنان",
                    "هر قانون هشدار می‌تواند به مدیر یا منشی پیامک بدهد. پیامک‌ها بین ساعت ۰۰ تا ۸ صبح ارسال نمی‌شوند، برای هر نفر در روز حداکثر ۱۰ پیامک می‌رود و متن آن فقط شما را به مرکز هشدارها هدایت می‌کند. می‌توانید خلاصه روزانه هشدارها را هم فعال کنید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
