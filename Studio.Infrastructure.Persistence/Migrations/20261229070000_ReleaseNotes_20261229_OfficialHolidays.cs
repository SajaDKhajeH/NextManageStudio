using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261229_OfficialHolidays : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 29),
                (ReleaseNoteCategory.Feature, "نوبت‌دهی", "نمایش تعطیلات رسمی در تقویم‌ها",
                    "نام مناسبت تعطیلات رسمی کشور در تقویم نوبت‌دهی و تقویم سالن دیده می‌شود. این فقط برای اطلاع است و روزی را نمی‌بندد؛ بستن روز مثل قبل از تقویم سالن انجام می‌شود."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
