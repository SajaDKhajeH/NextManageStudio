using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261211_CustomerBalances : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 11),
                (ReleaseNoteCategory.Feature, "مالی", "صفحه‌ی بدهکاران و بستانکاران",
                    "در منوی مالی، لیست مشتریانی که بدهکار یا بستانکارند را یک‌جا ببینید، بر اساس برچسب، تاریخ ثبت‌نام و مبلغ فیلتر کنید، بدهی را دریافت کنید، اعتبار مشتری را برگردانید و برای چند مشتری پیامک یادآوری بدهی بفرستید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {

        }
    }
}
