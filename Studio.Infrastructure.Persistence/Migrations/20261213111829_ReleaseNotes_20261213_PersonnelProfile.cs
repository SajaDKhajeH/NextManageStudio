using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;
using Microsoft.EntityFrameworkCore.Migrations;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261213_PersonnelProfile : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 13),
                (ReleaseNoteCategory.Feature, "پرسنل", "میز کار من و پرونده پرسنل",
                    "هر همکار از منوی «میز کار من» کارهای امروز و عقب‌افتاده، شیفت‌ها، پروژه‌ها و مراحل آماده‌سازی خودش را یک‌جا می‌بیند. مدیر و منشی با کلیک روی نام پرسنل در «مدیریت پرسنل» پرونده هر همکار را باز می‌کنند (پرونده مدیر فقط برای مدیر). بسته به نقش، پیگیری‌ها و هشدارهای مربوط به شخص هم نمایش داده می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
