using Microsoft.EntityFrameworkCore.Migrations;
using Studio.Domain.Enums;
using Studio.Infrastructure.Persistence.ReleaseNotes;

#nullable disable

namespace Studio.Infrastructure.Persistence.Migrations
{
    /// <inheritdoc />
    public partial class ReleaseNotes_20261217_InvoiceTemplate : Migration
    {
        /// <inheritdoc />
        protected override void Up(MigrationBuilder migrationBuilder)
        {
            ReleaseNoteDrafts.AddKeyed(migrationBuilder, new DateTime(2026, 12, 17),
                (ReleaseNoteCategory.Feature, "فاکتور", "چاپ فاکتور با طرح اختصاصی آتلیه",
                    "از «تنظیمات ← قالب فاکتور» تصویر طرح فاکتور خودتان (JPG یا PNG) را بارگذاری کنید و جای اطلاعات و جدول اقلام را روی آن مشخص کنید. پس از آن دکمه چاپ فاکتور در مدیریت فاکتورها و در صفحه پروژه، فایل PDF یا تصویر PNG با همین طرح می‌سازد."));
        }

        /// <inheritdoc />
        protected override void Down(MigrationBuilder migrationBuilder)
        {
        }
    }
}