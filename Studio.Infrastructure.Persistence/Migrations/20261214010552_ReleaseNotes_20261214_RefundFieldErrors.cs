using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261214_RefundFieldErrors : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 14),
                (ReleaseNoteCategory.Fix, "مالی", "پیام دقیق‌تر در «پرداخت به مشتری»",
                    "در صفحه‌ی مانده حساب مشتریان، اگر فیلدی در فرم «پرداخت به مشتری» خالی بماند، پیام همان فیلد را نام می‌برد و نشانگر روی آن می‌رود. فیلدهای الزامی با ستاره مشخص شده‌اند."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
