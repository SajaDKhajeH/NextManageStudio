using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261217_RefundsInPayments : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 17),
                (ReleaseNoteCategory.Feature, "مالی", "نمایش عودت وجه در مدیریت پرداختی‌ها",
                    "وجه‌هایی که به مشتری برگشت داده شده، کنار دریافت‌ها نمایش داده می‌شوند. می‌توانید بر اساس نوع تراکنش فیلتر کنید و جمع دریافت، جمع عودت و خالص را برای همه نتایج ببینید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
