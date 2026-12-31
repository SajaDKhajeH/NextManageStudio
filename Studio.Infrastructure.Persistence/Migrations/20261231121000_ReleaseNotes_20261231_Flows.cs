using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261231_Flows : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 31),
                (ReleaseNoteCategory.Feature, "روندها", "کارهای تکراری را به روندها بسپارید",
                    "در صفحهٔ «روندها» خودتان تعیین می‌کنید بعد از هر اتفاق چه کاری خودکار انجام شود. مثلاً وقتی کارهای پروژه به مرحلهٔ آخر رسید وضعیت پروژه عوض شود، یا وقتی بیعانه پرداخت شد پروژه ساخته شود و به مسئولش هشدار یا پیامک برود. نمونه‌های آماده هم هست و هر کاری که انجام شود در تاریخچه می‌ماند."),
                (ReleaseNoteCategory.Improvement, "روندها", "پیامک مراحل آماده‌سازی به صفحهٔ روندها رفت",
                    "پیامک‌هایی که برای مراحل عکس، فیلم و آلبوم روشن کرده بودید با همان متن و گیرنده‌ها کار می‌کنند، ولی از این پس تنظیمشان در صفحهٔ «روندها» است."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
