using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261217_ContractWord : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 17),
                (ReleaseNoteCategory.Improvement, "قرارداد", "دریافت قرارداد به‌صورت فایل Word",
                    "قرارداد پرشده حالا به‌صورت فایل Word دانلود می‌شود تا پیش از امضا قابل ویرایش باشد. نام فایل شامل شماره قرارداد، نام مشتری و تاریخ است. برای داشتن PDF، در Word از گزینه Save As استفاده کنید."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}
