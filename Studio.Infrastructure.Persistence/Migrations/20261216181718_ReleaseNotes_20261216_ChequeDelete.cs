using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261216_ChequeDelete : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 16),
                (ReleaseNoteCategory.Fix, "مالی", "رفع خطای حذف چک",
                    "حذف چکی که هنوز وصول نشده، دیگر با خطا متوقف نمی‌شود. با حذف چک، پرداخت مربوط به آن هم برگشت می‌خورد و مبلغ دوباره به بدهی مشتری اضافه می‌شود."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
