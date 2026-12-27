using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261224_UnifiedDesign : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 24),
                (ReleaseNoteCategory.Improvement, "عمومی", "ظاهر یکدست در همه صفحه‌ها",
                    "رنگ‌ها، دکمه‌ها، فیلدها، جدول‌ها، سربرگ صفحه‌ها و پنجره‌های بازشو در همه بخش‌ها یک شکل شدند. روش کار صفحه‌ها تغییری نکرده است."),
                (ReleaseNoteCategory.Improvement, "عمومی", "نمایش بهتر در موبایل",
                    "در موبایل فاصله اضافه دور صفحه‌ها برداشته شد و محتوا از همه عرض صفحه استفاده می‌کند. صفحه‌هایی که از کنار بیرون می‌زدند هم اصلاح شدند."),
                (ReleaseNoteCategory.Improvement, "عمومی", "منوی کناری خواناتر",
                    "فلش بخش‌های بازشوی منو عوض شد و بخش فعال و آیکن‌ها واضح‌تر دیده می‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
