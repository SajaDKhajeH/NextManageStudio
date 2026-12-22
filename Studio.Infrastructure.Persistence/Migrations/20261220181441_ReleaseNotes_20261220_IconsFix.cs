using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261220_IconsFix : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 20),
                (ReleaseNoteCategory.Fix, "عمومی", "نمایش دوباره آیکن‌های جاافتاده",
                    "برخی آیکن‌ها مثل دکمه چاپ، جستجو، بستن پنجره، حذف و آیکن‌های پنجره پرداخت و اطلاعات خانواده در بعضی صفحه‌ها خالی دیده می‌شدند. این آیکن‌ها حالا در همه صفحه‌ها درست نمایش داده می‌شوند."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
