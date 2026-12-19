using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261219_WebsiteBookingMethod : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 19),
                (ReleaseNoteCategory.Improvement, "نوبت‌دهی", "گزینه «وب‌سایت» در طریقه نوبت‌گیری",
                    "در فهرست «طریقه نوبت‌گیری» گزینه‌ی جدید «وب‌سایت» اضافه شد تا نوبت‌هایی که مشتریان از وب‌سایت آتلیه ثبت می‌کنند در گزارش‌ها جدا دیده شوند. این گزینه را نباید حذف کنید."));

        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
